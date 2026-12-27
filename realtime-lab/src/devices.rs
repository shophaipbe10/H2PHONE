use crate::{
    mailbox::Mailbox,
    protocol::{self, Phase, VideoFrame},
    rpc::Rpc,
};
use anyhow::{Context, Result, ensure};
use idevice::{
    IdeviceService,
    provider::{IdeviceProvider, UsbmuxdProvider},
    services::{
        dvt::xctest::{TestConfig, XCUITestService, listener::XCUITestListener},
        installation_proxy::InstallationProxyClient,
    },
    usbmuxd::{Connection, UsbmuxdAddr},
};
use serde::Serialize;
use serde_json::json;
use std::{
    collections::HashMap,
    sync::{Arc, Mutex},
    time::{Duration, Instant},
};
use tokio::{
    io::{AsyncReadExt, AsyncWriteExt},
    sync::{Notify, watch},
    task::JoinHandle,
    time::{sleep, timeout},
};

#[derive(Debug, Clone, Serialize, Default)]
#[serde(rename_all = "camelCase")]
pub struct Status {
    pub udid: String,
    pub control: bool,
    pub video: bool,
    pub control_message: String,
    pub video_message: String,
    pub queue_us: u64,
    pub rpc_us: u64,
    pub coalesced: u64,
    pub frames: u64,
    pub width: u32,
    pub height: u32,
}
pub struct Device {
    pub inbox: Arc<Mailbox>,
    pub video: watch::Sender<Option<VideoFrame>>,
    pub keyframe: Notify,
    pub status: Mutex<Status>,
    stop: watch::Sender<bool>,
}
impl Device {
    fn start(provider: UsbmuxdProvider) -> Arc<Self> {
        let (video, _) = watch::channel(None);
        let (stop, _) = watch::channel(false);
        let device = Arc::new(Self {
            inbox: Arc::new(Mailbox::default()),
            video,
            keyframe: Notify::new(),
            status: Mutex::new(Status {
                udid: provider.udid.clone(),
                control_message: "Đang tìm XCTest runner…".into(),
                video_message: "Chờ bật Screen Broadcast trên iPhone".into(),
                ..Status::default()
            }),
            stop,
        });
        tokio::spawn(control_loop(device.clone(), provider.clone()));
        tokio::spawn(video_loop(device.clone(), provider));
        device
    }
    pub fn close(&self) {
        self.inbox.close();
        self.stop.send_replace(true);
    }
    pub fn ready(&self) -> bool {
        self.status.lock().unwrap().control
    }
    pub fn snapshot(&self) -> Status {
        let mut s = self.status.lock().unwrap().clone();
        s.coalesced = self.inbox.coalesced();
        s
    }
}
#[derive(Default)]
pub struct Hub {
    pub devices: Mutex<HashMap<String, Arc<Device>>>,
    pub discovery_error: Mutex<String>,
}
impl Hub {
    pub fn snapshots(&self) -> Vec<Status> {
        self.devices
            .lock()
            .unwrap()
            .values()
            .map(|d| d.snapshot())
            .collect()
    }
    pub fn cancel_owner(&self, owner: u64) {
        for d in self.devices.lock().unwrap().values() {
            d.inbox.cancel_owner(owner);
        }
    }
    pub fn close(&self) {
        for d in self.devices.lock().unwrap().values() {
            d.close();
        }
    }
    pub async fn discover(self: Arc<Self>) {
        loop {
            let result = async {
                let address = UsbmuxdAddr::from_env_var()?;
                let rows = address.connect(1).await?.get_devices().await?;
                let usb: Vec<_> = rows
                    .into_iter()
                    .filter(|d| d.connection_type == Connection::Usb)
                    .collect();
                let mut devices = self.devices.lock().unwrap();
                devices.retain(|id, device| {
                    let keep = usb.iter().any(|p| &p.udid == id);
                    if !keep {
                        device.close();
                    }
                    keep
                });
                for phone in usb {
                    devices.entry(phone.udid.clone()).or_insert_with(|| {
                        Device::start(phone.to_provider(address.clone(), "H2RealtimeLab"))
                    });
                }
                Ok::<_, anyhow::Error>(())
            };
            match timeout(Duration::from_secs(4), result).await {
                Ok(Ok(())) => self.discovery_error.lock().unwrap().clear(),
                other => {
                    *self.discovery_error.lock().unwrap() =
                        format!("Không đọc được Apple USB: {other:?}");
                    self.close();
                    self.devices.lock().unwrap().clear();
                }
            }
            sleep(Duration::from_secs(2)).await;
        }
    }
}

struct Listener;
impl XCUITestListener for Listener {}
struct Runner(JoinHandle<()>);
impl Drop for Runner {
    fn drop(&mut self) {
        self.0.abort();
    }
}
async fn launch_runner(provider: UsbmuxdProvider) -> Result<Runner> {
    let mut install = InstallationProxyClient::connect(&provider).await?;
    let bundle = if let Ok(bundle) = std::env::var("H2LAB_RUNNER_BUNDLE") {
        bundle
    } else {
        let apps = install.get_apps(None, None).await?;
        let matches: Vec<_> = apps
            .iter()
            .filter(|(_, info)| {
                info.as_dictionary()
                    .and_then(|d| d.get("CFBundleExecutable"))
                    .and_then(|v| v.as_string())
                    == Some("H2LabRunner-Runner")
            })
            .map(|(id, _)| id.clone())
            .collect();
        ensure!(
            matches.len() == 1,
            "Cài IPA H2LabRunner đã ký. Nếu có nhiều runner, đặt H2LAB_RUNNER_BUNDLE."
        );
        matches[0].clone()
    };
    let config = TestConfig::from_installation_proxy(&mut install, &bundle, None).await?;
    Ok(Runner(tokio::spawn(async move {
        let service = XCUITestService::new(Arc::new(provider));
        if let Err(error) = service.run(config, &mut Listener, None).await {
            eprintln!("XCTest runner ended: {error}");
        }
    })))
}
async fn connect_control(provider: &UsbmuxdProvider) -> Result<(Rpc, Option<Runner>)> {
    if let Ok(Ok(mut rpc)) = timeout(Duration::from_secs(2), Rpc::connect(provider)).await
        && let Ok(Ok(status)) =
            timeout(Duration::from_secs(2), rpc.call("lab.status", json!({}))).await
    {
        ensure!(
            status["protocol"] == 1 && status["touchAvailable"] == true,
            "Runner thiếu API XCTest touch"
        );
        return Ok((rpc, None));
    }
    let runner = timeout(Duration::from_secs(12), launch_runner(provider.clone())).await??;
    for _ in 0..40 {
        if runner.0.is_finished() {
            anyhow::bail!("XCTest đã dừng. Kiểm tra IPA ký, Developer Mode và DDI.");
        }
        if let Ok(Ok(mut rpc)) = timeout(Duration::from_secs(2), Rpc::connect(provider)).await
            && let Ok(Ok(status)) =
                timeout(Duration::from_secs(2), rpc.call("lab.status", json!({}))).await
        {
            ensure!(
                status["protocol"] == 1 && status["touchAvailable"] == true,
                "Runner thiếu API XCTest touch"
            );
            return Ok((rpc, Some(runner)));
        }
        sleep(Duration::from_millis(500)).await;
    }
    anyhow::bail!("Runner chưa sẵn sàng sau khi khởi động. Kiểm tra pairing/DDI.")
}
async fn control_loop(device: Arc<Device>, provider: UsbmuxdProvider) {
    let mut stop = device.stop.subscribe();
    loop {
        if *stop.borrow() {
            break;
        }
        let connected = tokio::select! { _ = stop.changed() => break, result = connect_control(&provider) => result };
        match connected {
            Ok((mut rpc, _runner)) => {
                {
                    let mut s = device.status.lock().unwrap();
                    s.control = true;
                    s.control_message = "XCTest sẵn sàng · live touch thử nghiệm".into();
                }
                let mut held = None;
                let result: Result<()> = async {
                    loop {
                        let event = tokio::select! {
                            _ = stop.changed() => break,
                            event = device.inbox.next() => { let Some(e) = event else { break }; e },
                            _ = sleep(Duration::from_secs(1)) => { timeout(Duration::from_secs(2), rpc.call("lab.status", json!({}))).await??; continue; }
                        };
                        // Avoid replaying a stale DOWN after a slow runner startup.
                        if event.received.elapsed() > Duration::from_millis(500) && event.touch.phase == Phase::Down { continue; }
                        if event.touch.phase == Phase::Down { held = Some((event.owner, event.touch.gesture.clone())); }
                        if held.as_ref().is_none_or(|(owner, g)| *owner != event.owner || g != &event.touch.gesture) { continue; }
                        let queue_us = event.received.elapsed().as_micros() as u64;
                        let start = Instant::now();
                        timeout(Duration::from_secs(2), rpc.call("lab.touch", serde_json::to_value(&event.touch)?)).await??;
                        { let mut s = device.status.lock().unwrap(); s.queue_us = queue_us; s.rpc_us = start.elapsed().as_micros() as u64; }
                        if matches!(event.touch.phase, Phase::Up | Phase::Cancel) { held = None; }
                    }
                    Ok(())
                }.await;
                // No replay after an uncertain transport failure. The runner's own
                // watchdog also attempts release if this connection no longer works.
                let _ = timeout(
                    Duration::from_millis(750),
                    rpc.call("lab.release", json!({})),
                )
                .await;
                if let Some((owner, _)) = held {
                    device.inbox.cancel_owner(owner);
                }
                {
                    let mut s = device.status.lock().unwrap();
                    s.control = false;
                    s.control_message = result
                        .err()
                        .map(|e| e.to_string())
                        .unwrap_or_else(|| "Đã dừng".into());
                }
            }
            Err(error) => {
                let mut s = device.status.lock().unwrap();
                s.control = false;
                s.control_message = error.to_string();
            }
        }
        tokio::select! { _ = stop.changed() => break, _ = sleep(Duration::from_secs(4)) => {} }
    }
}

async fn read_video(device: &Device, provider: &UsbmuxdProvider) -> Result<()> {
    let connection = timeout(
        Duration::from_secs(3),
        provider.connect(protocol::VIDEO_PORT),
    )
    .await??;
    let socket = connection.get_socket().context("Không có socket video")?;
    let (mut reader, mut writer) = tokio::io::split(socket);
    let mut serial = 0;
    loop {
        let receive = async {
            let length = reader.read_u32().await? as usize;
            ensure!(
                (protocol::VIDEO_HEADER + 5..=protocol::MAX_FRAME).contains(&length),
                "Frame quá lớn hoặc sai protocol"
            );
            let mut bytes = vec![0; length];
            reader.read_exact(&mut bytes).await?;
            Ok::<_, anyhow::Error>(bytes)
        };
        // Do not cancel a partially read frame when a keyframe is requested.
        tokio::pin!(receive);
        let bytes = loop {
            tokio::select! {
                result = &mut receive => break result?,
                _ = device.keyframe.notified() => writer.write_all(&[1]).await?,
            }
        };
        serial += 1;
        let frame = protocol::parse_video(bytes.into(), serial)?;
        {
            let mut s = device.status.lock().unwrap();
            s.video = true;
            s.video_message = "ReplayKit · H.264".into();
            s.frames += 1;
            s.width = u32::from_be_bytes(frame.bytes[4..8].try_into()?);
            s.height = u32::from_be_bytes(frame.bytes[8..12].try_into()?);
        }
        device.video.send_replace(Some(frame));
    }
}
async fn video_loop(device: Arc<Device>, provider: UsbmuxdProvider) {
    let mut stop = device.stop.subscribe();
    loop {
        if *stop.borrow() {
            break;
        }
        let result = tokio::select! { _ = stop.changed() => break, result = read_video(&device, &provider) => result };
        if let Err(error) = result {
            let mut s = device.status.lock().unwrap();
            s.video = false;
            s.video_message = format!("Bật Screen Broadcast trong H2 Lab: {error}");
        }
        device.video.send_replace(None);
        tokio::select! { _ = stop.changed() => break, _ = sleep(Duration::from_secs(1)) => {} }
    }
}
