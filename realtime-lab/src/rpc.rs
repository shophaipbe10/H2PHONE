use crate::protocol::CONTROL_PORT;
use anyhow::{Context, Result, bail, ensure};
use idevice::{ReadWrite, provider::IdeviceProvider};
use serde_json::{Value, json};
use tokio::io::{AsyncBufReadExt, AsyncReadExt, AsyncWriteExt, BufStream};

pub struct Rpc {
    stream: BufStream<Box<dyn ReadWrite>>,
    sequence: u64,
}
impl Rpc {
    pub async fn connect(provider: &dyn IdeviceProvider) -> Result<Self> {
        let connection = provider.connect(CONTROL_PORT).await?;
        let stream = connection.get_socket().context("Không có socket runner")?;
        Ok(Self::new(stream))
    }
    fn new(stream: Box<dyn ReadWrite>) -> Self {
        Self {
            stream: BufStream::new(stream),
            sequence: 0,
        }
    }
    pub async fn call(&mut self, method: &str, params: Value) -> Result<Value> {
        self.sequence += 1;
        let body = serde_json::to_vec(
            &json!({"jsonrpc":"2.0", "id": self.sequence, "method": method, "params":params}),
        )?;
        self.stream.write_all(format!("POST /rpc HTTP/1.1\r\nHost: localhost\r\nContent-Type: application/json\r\nContent-Length: {}\r\nConnection: keep-alive\r\n\r\n", body.len()).as_bytes()).await?;
        self.stream.write_all(&body).await?;
        self.stream.flush().await?;
        let mut line = String::new();
        self.read_header_line(&mut line).await?;
        ensure!(
            line.starts_with("HTTP/1.1 200 "),
            "Runner trả HTTP lỗi: {}",
            line.trim()
        );
        let mut length = None;
        for _ in 0..32 {
            line.clear();
            self.read_header_line(&mut line).await?;
            if line == "\r\n" {
                break;
            }
            if let Some((name, value)) = line.split_once(':')
                && name.eq_ignore_ascii_case("content-length")
            {
                length = Some(value.trim().parse::<usize>()?);
            }
        }
        let length = length.context("Runner thiếu Content-Length")?;
        ensure!(length <= 65536, "Phản hồi runner quá lớn");
        let mut bytes = vec![0; length];
        self.stream.read_exact(&mut bytes).await?;
        let value: Value = serde_json::from_slice(&bytes)?;
        ensure!(value["id"] == self.sequence, "Runner trả sai RPC id");
        if let Some(error) = value.get("error") {
            bail!("{}", error["message"].as_str().unwrap_or("XCTest lỗi"));
        }
        value.get("result").cloned().context("Runner thiếu result")
    }
    async fn read_header_line(&mut self, line: &mut String) -> Result<()> {
        // Bound the read itself, not just the resulting allocation.
        let n = (&mut self.stream).take(8193).read_line(line).await?;
        ensure!(
            n > 0 && n <= 8192 && line.ends_with('\n'),
            "Header runner không hợp lệ"
        );
        Ok(())
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::{
        mailbox::Mailbox,
        protocol::{Phase, Touch},
    };
    use std::{sync::Arc, time::Duration};
    use tokio::sync::oneshot;

    async fn runner(
        socket: tokio::io::DuplexStream,
        mut gate: Option<oneshot::Receiver<()>>,
    ) -> Vec<Value> {
        let mut socket = BufStream::new(socket);
        let mut calls = Vec::new();
        for index in 0..3 {
            let mut length = 0;
            loop {
                let mut line = String::new();
                socket.read_line(&mut line).await.unwrap();
                if let Some(v) = line.strip_prefix("Content-Length: ") {
                    length = v.trim().parse().unwrap();
                }
                if line == "\r\n" {
                    break;
                }
            }
            let mut b = vec![0; length];
            socket.read_exact(&mut b).await.unwrap();
            let call: Value = serde_json::from_slice(&b).unwrap();
            if index == 0
                && let Some(wait) = gate.take()
            {
                let _ = wait.await;
            }
            let payload = serde_json::to_vec(
                &json!({"jsonrpc":"2.0", "id":call["id"], "result":{"submitted":true}}),
            )
            .unwrap();
            socket
                .write_all(
                    format!(
                        "HTTP/1.1 200 OK\r\nContent-Length: {}\r\n\r\n",
                        payload.len()
                    )
                    .as_bytes(),
                )
                .await
                .unwrap();
            // Deliberately fragment the payload to exercise real framed reads.
            for part in payload.chunks(3) {
                socket.write_all(part).await.unwrap();
                socket.flush().await.unwrap();
            }
            calls.push(call);
        }
        calls
    }
    async fn dispatch(q: Arc<Mailbox>, socket: tokio::io::DuplexStream) {
        let mut rpc = Rpc::new(Box::new(socket));
        for _ in 0..3 {
            let event = q.next().await.unwrap();
            rpc.call("lab.touch", serde_json::to_value(event.touch).unwrap())
                .await
                .unwrap();
        }
    }
    #[tokio::test]
    async fn stalled_runner_does_not_block_other_phone_or_drop_final_move_before_up() {
        let slow = Arc::new(Mailbox::default());
        let fast = Arc::new(Mailbox::default());
        for q in [&slow, &fast] {
            let sample = |phase, sequence, x| Touch {
                phase,
                sequence,
                x,
                y: 0.5,
                gesture: "g".into(),
                sample_time_us: sequence as u64 * 1000,
                rotation: 0,
            };
            q.push(1, sample(Phase::Down, 0, 0.1)).unwrap();
            for n in 1..=100 {
                q.push(1, sample(Phase::Move, n, n as f64 / 100.)).unwrap();
            }
            q.push(1, sample(Phase::Up, 101, 1.)).unwrap();
        }
        let (slow_pc, slow_phone) = tokio::io::duplex(4096);
        let (fast_pc, fast_phone) = tokio::io::duplex(4096);
        let (release, wait) = oneshot::channel();
        let slow_runner = tokio::spawn(runner(slow_phone, Some(wait)));
        let fast_runner = tokio::spawn(runner(fast_phone, None));
        let slow_writer = tokio::spawn(dispatch(slow, slow_pc));
        let fast_writer = tokio::spawn(dispatch(fast, fast_pc));
        tokio::time::timeout(Duration::from_secs(2), fast_writer)
            .await
            .unwrap()
            .unwrap();
        assert!(!slow_writer.is_finished());
        let received = fast_runner.await.unwrap();
        assert_eq!(
            received
                .iter()
                .map(|v| v["params"]["phase"].as_str().unwrap())
                .collect::<Vec<_>>(),
            ["down", "move", "up"]
        );
        assert_eq!(received[1]["params"]["sequence"], 100);
        assert_eq!(received[2]["params"]["x"], 1.0);
        release.send(()).unwrap();
        slow_writer.await.unwrap();
        slow_runner.await.unwrap();
    }
}
