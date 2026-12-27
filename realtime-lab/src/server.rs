use crate::{devices::Hub, protocol::Touch};
use axum::{
    Json, Router,
    extract::{
        Path, Query, State,
        ws::{Message, WebSocket, WebSocketUpgrade},
    },
    http::{HeaderMap, StatusCode},
    response::{Html, IntoResponse, Response},
    routing::get,
};
use futures_util::{SinkExt, StreamExt};
use serde::Deserialize;
use serde_json::json;
use std::{
    sync::{
        Arc,
        atomic::{AtomicU64, Ordering},
    },
    time::Duration,
};

#[derive(Clone)]
pub struct App {
    pub hub: Arc<Hub>,
    pub token: String,
    pub origin: String,
}
static NEXT_OWNER: AtomicU64 = AtomicU64::new(1);
#[derive(Deserialize)]
pub struct Access {
    token: String,
}
pub fn router(app: App) -> Router {
    Router::new().route("/", get(|| async { Html(include_str!("../web/index.html")) }))
        .route("/app.js", get(|| async { ([("content-type", "text/javascript; charset=utf-8")], include_str!("../web/app.js")) }))
        .route("/style.css", get(|| async { ([("content-type", "text/css; charset=utf-8")], include_str!("../web/style.css")) }))
        .route("/api/devices", get(status))
        .route("/control", get(control))
        .route("/video/{id}", get(video))
        .layer(axum::middleware::from_fn(|req, next: axum::middleware::Next| async move {
            let mut response = next.run(req).await;
            response.headers_mut().insert("content-security-policy", "default-src 'self'; script-src 'self'; style-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; object-src 'none'".parse().unwrap());
            response.headers_mut().insert("cache-control", "no-store".parse().unwrap());
            response.headers_mut().insert("x-content-type-options", "nosniff".parse().unwrap()); response
        }))
        .with_state(app)
}

async fn status(State(app): State<App>, headers: HeaderMap) -> Response {
    if headers.get("x-h2-session").and_then(|v| v.to_str().ok()) != Some(&app.token) {
        return StatusCode::UNAUTHORIZED.into_response();
    }
    Json(json!({"devices":app.hub.snapshots(), "error":app.hub.discovery_error.lock().unwrap().clone(), "experimentalLiveTouch":true})).into_response()
}
fn allowed(app: &App, headers: &HeaderMap, access: &Access) -> bool {
    access.token == app.token
        && headers.get("origin").and_then(|v| v.to_str().ok()) == Some(&app.origin)
}
async fn control(
    State(app): State<App>,
    Query(access): Query<Access>,
    headers: HeaderMap,
    ws: WebSocketUpgrade,
) -> Response {
    if !allowed(&app, &headers, &access) {
        return StatusCode::UNAUTHORIZED.into_response();
    }
    ws.max_message_size(32768)
        .on_upgrade(move |socket| control_socket(socket, app.hub))
        .into_response()
}
#[derive(Deserialize)]
#[serde(tag = "action", rename_all = "lowercase", deny_unknown_fields)]
enum Command {
    Touch { targets: Vec<String>, touch: Touch },
    Cancel,
    Heartbeat,
}
type ControlGroup = (String, Vec<(Arc<crate::devices::Device>, u8)>);
async fn control_socket(mut socket: WebSocket, hub: Arc<Hub>) {
    let owner = NEXT_OWNER.fetch_add(1, Ordering::Relaxed);
    let mut group: Option<ControlGroup> = None;
    loop {
        let message = match tokio::time::timeout(Duration::from_secs(2), socket.next()).await {
            Ok(Some(Ok(Message::Text(text)))) => text,
            Ok(Some(Ok(Message::Ping(_)))) => continue,
            _ => break,
        };
        let result: anyhow::Result<()> = (|| {
            match serde_json::from_str::<Command>(&message)? {
                Command::Heartbeat => {}
                Command::Cancel => {
                    hub.cancel_owner(owner);
                    group = None;
                }
                Command::Touch { targets, touch } => {
                    touch.validate()?;
                    if touch.phase == crate::protocol::Phase::Down {
                        anyhow::ensure!(
                            group.is_none(),
                            "Nhả gesture trước khi bắt đầu gesture mới"
                        );
                        anyhow::ensure!(
                            !targets.is_empty() && targets.len() <= 64,
                            "Chọn từ 1 đến 64 máy"
                        );
                        let map = hub.devices.lock().unwrap();
                        let mut unique = std::collections::HashSet::new();
                        let mut selected = Vec::new();
                        for id in targets {
                            anyhow::ensure!(unique.insert(id.clone()), "Thiết bị bị trùng");
                            let d = map
                                .get(&id)
                                .ok_or_else(|| anyhow::anyhow!("iPhone đã ngắt kết nối"))?;
                            anyhow::ensure!(d.ready(), "XCTest chưa sẵn sàng trên một máy đã chọn");
                            let rotation = d
                                .video
                                .borrow()
                                .as_ref()
                                .map(|f| f.bytes[2])
                                .ok_or_else(|| {
                                    anyhow::anyhow!(
                                        "Một máy đã chọn chưa có video để xác định hướng màn hình"
                                    )
                                })?;
                            selected.push((d.clone(), rotation));
                        }
                        group = Some((touch.gesture.clone(), selected));
                    }
                    let (gesture, devices) = group
                        .as_ref()
                        .ok_or_else(|| anyhow::anyhow!("Chưa có DOWN"))?;
                    anyhow::ensure!(&touch.gesture == gesture, "Sai gesture");
                    // Only enqueue here; no RPC await and no all-device completion barrier.
                    for (device, rotation) in devices {
                        anyhow::ensure!(
                            device
                                .video
                                .borrow()
                                .as_ref()
                                .is_some_and(|f| f.bytes[2] == *rotation),
                            "Một máy đã xoay hoặc mất hình; đã dừng gesture"
                        );
                        let mut event = touch.clone();
                        event.rotation = *rotation;
                        device.inbox.push(owner, event)?;
                    }
                    if matches!(
                        touch.phase,
                        crate::protocol::Phase::Up | crate::protocol::Phase::Cancel
                    ) {
                        group = None;
                    }
                }
            }
            Ok(())
        })();
        if let Err(error) = result {
            hub.cancel_owner(owner);
            group = None;
            if socket
                .send(Message::Text(
                    json!({"error":error.to_string()}).to_string().into(),
                ))
                .await
                .is_err()
            {
                break;
            }
        }
    }
    hub.cancel_owner(owner);
}
async fn video(
    State(app): State<App>,
    Path(id): Path<String>,
    Query(access): Query<Access>,
    headers: HeaderMap,
    ws: WebSocketUpgrade,
) -> Response {
    if !allowed(&app, &headers, &access) {
        return StatusCode::UNAUTHORIZED.into_response();
    }
    let device = app.hub.devices.lock().unwrap().get(&id).cloned();
    let Some(device) = device else {
        return StatusCode::NOT_FOUND.into_response();
    };
    ws.on_upgrade(move |socket| async move {
        let (mut writer, mut reader) = socket.split();
        let mut frames = device.video.subscribe(); let mut last = 0; let mut needs_key = true;
        device.keyframe.notify_one();
        loop {
            let frame = frames.borrow_and_update().clone();
            if let Some(frame) = frame.filter(|frame| frame.serial != last) {
                if last != 0 && frame.serial != last + 1 { needs_key = true; device.keyframe.notify_one(); }
                last = frame.serial;
                if frame.key { needs_key = false; }
                if !needs_key && !matches!(tokio::time::timeout(Duration::from_millis(500), writer.send(Message::Binary(frame.bytes))).await, Ok(Ok(()))) { break; }
            } else if frames.borrow().is_none() { needs_key = true; last = 0; }
            tokio::select! {
                changed = frames.changed() => if changed.is_err() { break; },
                message = reader.next() => match message {
                    Some(Ok(Message::Text(text))) if text == "keyframe" => { needs_key = true; device.keyframe.notify_one(); },
                    Some(Ok(Message::Ping(_))) => {},
                    _ => break,
                }
            }
        }
    }).into_response()
}

#[cfg(test)]
mod tests {
    use super::*;
    use axum::{body::Body, http::Request};
    use tower::ServiceExt;
    #[tokio::test]
    async fn device_data_requires_session_capability() {
        let app = router(App {
            hub: Arc::new(Hub::default()),
            token: "private".into(),
            origin: "http://127.0.0.1:1234".into(),
        });
        let denied = app
            .clone()
            .oneshot(
                Request::builder()
                    .uri("/api/devices")
                    .body(Body::empty())
                    .unwrap(),
            )
            .await
            .unwrap();
        assert_eq!(denied.status(), StatusCode::UNAUTHORIZED);
        let ok = app
            .oneshot(
                Request::builder()
                    .uri("/api/devices")
                    .header("x-h2-session", "private")
                    .body(Body::empty())
                    .unwrap(),
            )
            .await
            .unwrap();
        assert_eq!(ok.status(), StatusCode::OK);
        assert!(ok.headers().contains_key("content-security-policy"));
    }
}
