//! Startup/USB forwarding only. No HID service, video or automatic gesture.
use anyhow::{Context, Result, ensure};
use idevice::{
    IdeviceService,
    dvt::xctest::{TestConfig, XCUITestService, listener::XCUITestListener},
    installation_proxy::InstallationProxyClient,
    provider::{IdeviceProvider, UsbmuxdProvider},
    usbmuxd::{Connection, UsbmuxdAddr},
};
use serde_json::{Value, json};
use std::{sync::Arc, time::Duration};
use tokio::{
    io::{AsyncReadExt, AsyncWriteExt},
    net::TcpListener,
    time::{sleep, timeout},
};

fn emit(v: Value) {
    println!("{v}");
}
struct Listener;
impl XCUITestListener for Listener {}
struct Runner(tokio::task::JoinHandle<Result<()>>);
impl Drop for Runner {
    fn drop(&mut self) {
        self.0.abort();
    }
}
async fn caps(p: &UsbmuxdProvider) -> Result<Value> {
    timeout(Duration::from_secs(2),async{
        let mut s=p.connect(12016).await?.get_socket().context("Missing probe socket")?;
        let body=br#"{"method":"caps"}"#;
        s.write_all(format!("POST /probe HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\nContent-Type: application/json\r\nContent-Length: {}\r\n\r\n",body.len()).as_bytes()).await?;
        s.write_all(body).await?;s.flush().await?;
        let mut bytes=Vec::new();s.take(65537).read_to_end(&mut bytes).await?;
        ensure!(bytes.len()<=65536,"Probe response too large");
        let boundary=bytes.windows(4).position(|w|w==b"\r\n\r\n").context("Invalid probe response")?;
        let value:Value=serde_json::from_slice(&bytes[boundary+4..])?;
        ensure!(value.pointer("/result/pathClass").and_then(Value::as_bool)==Some(true),"Wrong endpoint or XCTest classes unavailable");
        Ok(value)
    }).await?
}
async fn serve() -> Result<()> {
    let argument = std::env::args()
        .nth(1)
        .context("Usage: H2EventProbeHost --list | UDID")?;
    let address = UsbmuxdAddr::from_env_var()?;
    if argument == "--list" {
        let phones = timeout(Duration::from_secs(5), async {
            address.connect(1).await?.get_devices().await
        })
        .await??;
        emit(
            json!({"devices":phones.into_iter().filter(|p|p.connection_type==Connection::Usb).map(|p|p.udid).collect::<Vec<_>>()}),
        );
        return Ok(());
    }
    ensure!(
        argument.len() <= 64 && argument.chars().all(|c| c.is_ascii_hexdigit() || c == '-'),
        "Invalid UDID"
    );
    let phone = timeout(Duration::from_secs(5), async {
        address.connect(1).await?.get_device(&argument).await
    })
    .await??;
    ensure!(
        phone.connection_type == Connection::Usb,
        "Select a USB iPhone"
    );
    let provider = phone.to_provider(address, "H2EventProbeHost");
    let mut runner = None;
    if caps(&provider).await.is_err() {
        emit(json!({"type":"status","message":"Đang tìm H2EventProbeRunner đã ký/cài…"}));
        let mut install = timeout(
            Duration::from_secs(10),
            InstallationProxyClient::connect(&provider),
        )
        .await??;
        let apps = timeout(Duration::from_secs(15), install.get_apps(None, None)).await??;
        let bundles: Vec<_> = apps
            .iter()
            .filter(|(_, v)| {
                v.as_dictionary()
                    .and_then(|d| d.get("CFBundleExecutable"))
                    .and_then(|v| v.as_string())
                    == Some("H2EventProbeRunner-Runner")
            })
            .map(|(id, _)| id.clone())
            .collect();
        ensure!(
            bundles.len() == 1,
            "Cần cài đúng một H2EventProbeRunner-Runner đã ký. Tìm thấy {} runner.",
            bundles.len()
        );
        let app_ids: Vec<_> = apps
            .iter()
            .filter(|(_, v)| {
                v.as_dictionary()
                    .and_then(|d| d.get("CFBundleExecutable"))
                    .and_then(|v| v.as_string())
                    == Some("H2EventProbe")
            })
            .map(|(id, _)| id.clone())
            .collect();
        ensure!(
            app_ids.len() == 1,
            "Cần cài đúng một app H2EventProbe. Tìm thấy {} app.",
            app_ids.len()
        );
        // ProbeRunner currently uses this target id explicitly; fail clearly
        // instead of launching a different app after a signer renames it.
        if app_ids[0] != "dev.h2phone.eventprobe" {
            emit(
                json!({"type":"status","message":format!("App đã ký có bundle {}. Nếu nút Mở app test không hoạt động, mở H2 Event Probe trực tiếp trên iPhone.",app_ids[0])}),
            );
        }
        let config = timeout(
            Duration::from_secs(15),
            TestConfig::from_installation_proxy(&mut install, &bundles[0], None),
        )
        .await??;
        let p = provider.clone();
        emit(
            json!({"type":"status","message":"Đang khởi động XCTest runner; giữ iPhone mở khóa…"}),
        );
        let mut task = Runner(tokio::spawn(async move {
            XCUITestService::new(Arc::new(p))
                .run(config, &mut Listener, None)
                .await?;
            Ok(())
        }));
        let deadline = tokio::time::Instant::now() + Duration::from_secs(45);
        loop {
            tokio::select! {
                result=&mut task.0=>{result??;anyhow::bail!("XCTest test plan ended before probe became ready")},
                _=sleep(Duration::from_millis(300))=>{}
            }
            if caps(&provider).await.is_ok() {
                break;
            }
            if tokio::time::Instant::now() >= deadline {
                anyhow::bail!(
                    "Runner chưa mở port 12016. Kiểm tra Developer Mode, Trust, chữ ký và DDI."
                );
            }
        }
        runner = Some(task);
    }
    let listener = TcpListener::bind(("127.0.0.1", 0)).await?;
    let port = listener.local_addr()?.port();
    emit(
        json!({"type":"ready","host":"127.0.0.1","port":port,"ownedRunner":runner.is_some(),"message":"Runner sẵn sàng; chưa gửi thao tác chạm"}),
    );
    let mut tasks = tokio::task::JoinSet::new();
    loop {
        tokio::select! {
            _=tokio::signal::ctrl_c()=>break,
            result=listener.accept()=>{
                let(mut local,_)=result?;let p=provider.clone();
                tasks.spawn(async move{let result=timeout(Duration::from_secs(10),async{let mut remote=p.connect(12016).await?.get_socket().context("Probe USB socket")?;tokio::io::copy_bidirectional(&mut local,&mut remote).await?;Ok::<_,anyhow::Error>(())}).await;if let Err(e)=result{eprintln!("Probe forward timeout: {e}");}});
            },
            _=tasks.join_next(),if !tasks.is_empty()=>{}
        }
    }
    tasks.abort_all();
    drop(runner);
    Ok(())
}
#[tokio::main]
async fn main() {
    if std::env::args().nth(1).as_deref() == Some("--list") {
        if let Err(e) = serve().await {
            emit(json!({"type":"error","message":format!("{e:#}")}));
            std::process::exit(1);
        }
        return;
    }
    let mut stdin = tokio::io::stdin();
    let mut byte = [0u8; 1];
    tokio::select! {
        result=serve()=>{if let Err(e)=result{emit(json!({"type":"error","message":format!("{e:#}")}));std::process::exit(1);}},
        _=stdin.read(&mut byte)=>{},
        _=tokio::signal::ctrl_c()=>{}
    }
}
