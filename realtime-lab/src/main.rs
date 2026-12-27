mod devices;
mod mailbox;
mod protocol;
mod rpc;
mod server;

use anyhow::Result;
use std::sync::Arc;

fn main() -> Result<()> {
    let runtime = tokio::runtime::Builder::new_multi_thread()
        .enable_all()
        .build()?;
    let hub = Arc::new(devices::Hub::default());
    let listener = runtime.block_on(tokio::net::TcpListener::bind(("127.0.0.1", 0)))?;
    let origin = format!("http://{}", listener.local_addr()?);
    let token = uuid::Uuid::new_v4().to_string();
    let url = format!("{origin}/#{token}");
    let app = server::App {
        hub: hub.clone(),
        origin: origin.clone(),
        token,
    };
    runtime.spawn(axum::serve(listener, server::router(app)).into_future());
    if !std::env::args().any(|a| a == "--no-discovery") {
        runtime.spawn(hub.clone().discover());
    }
    println!("H2 Realtime Lab · {origin} · video + XCTest continuation EXPERIMENTAL");
    if std::env::args().any(|a| a == "--headless") {
        // Explicit diagnostic mode; token is needed by an authorized local test client.
        println!("LAB_URL={url}");
        runtime.block_on(tokio::signal::ctrl_c())?;
    } else {
        #[cfg(windows)]
        desktop(&url, &origin, hub.clone())?;
        #[cfg(not(windows))]
        {
            println!("LAB_URL={url}");
            runtime.block_on(tokio::signal::ctrl_c())?;
        }
    }
    hub.close();
    runtime.shutdown_timeout(std::time::Duration::from_secs(3));
    Ok(())
}

#[cfg(windows)]
fn desktop(url: &str, origin: &str, hub: Arc<devices::Hub>) -> Result<()> {
    use tao::{
        dpi::LogicalSize,
        event::{Event, WindowEvent},
        event_loop::{ControlFlow, EventLoopBuilder},
        window::WindowBuilder,
    };
    let smoke = std::env::args().any(|a| a == "--smoke");
    let events = EventLoopBuilder::<()>::with_user_event().build();
    let proxy = events.create_proxy();
    let window = WindowBuilder::new()
        .with_title("H2 Realtime Lab")
        .with_inner_size(LogicalSize::new(1280., 820.))
        .with_min_inner_size(LogicalSize::new(540., 400.))
        .with_visible(!smoke)
        .build(&events)?;
    let prefix = format!("{origin}/");
    let webview = wry::WebViewBuilder::new()
        .with_url(url)
        .with_devtools(cfg!(debug_assertions))
        .with_navigation_handler(move |url| url.starts_with(&prefix))
        .with_ipc_handler(move |request| {
            if smoke && request.body() == "h2lab-ready" {
                println!("PASS: WebView2 loaded embedded lab UI");
                let _ = proxy.send_event(());
            }
        })
        .build(&window)?;
    events.run(move |event, _, flow| {
        let _keep_alive = (&window, &webview);
        *flow = ControlFlow::Wait;
        if matches!(
            event,
            Event::WindowEvent {
                event: WindowEvent::CloseRequested,
                ..
            } | Event::UserEvent(())
        ) {
            hub.close();
            *flow = ControlFlow::Exit;
        }
    });
}

use std::future::IntoFuture;
