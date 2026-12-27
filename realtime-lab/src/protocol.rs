use anyhow::{Result, ensure};
use bytes::Bytes;
use serde::{Deserialize, Serialize};
use std::time::Instant;

pub const VIDEO_PORT: u16 = 12005;
pub const CONTROL_PORT: u16 = 12004;
pub const MAX_FRAME: usize = 4 * 1024 * 1024;
pub const VIDEO_HEADER: usize = 20;

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "lowercase")]
pub enum Phase {
    Down,
    Move,
    Up,
    Cancel,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct Touch {
    pub phase: Phase,
    pub gesture: String,
    pub sequence: u32,
    pub x: f64,
    pub y: f64,
    pub sample_time_us: u64,
    #[serde(default)]
    pub rotation: u8,
}

impl Touch {
    pub fn validate(&self) -> Result<()> {
        ensure!(
            !self.gesture.is_empty() && self.gesture.len() <= 80,
            "Gesture không hợp lệ"
        );
        ensure!(
            self.x.is_finite()
                && self.y.is_finite()
                && (0.0..=1.0).contains(&self.x)
                && (0.0..=1.0).contains(&self.y),
            "Tọa độ phải nằm trong 0–1"
        );
        ensure!(
            self.phase != Phase::Down || self.sequence == 0,
            "DOWN phải có sequence 0"
        );
        ensure!(self.rotation <= 3, "Hướng màn hình không hợp lệ");
        Ok(())
    }
}

#[derive(Clone, Debug)]
pub struct QueuedTouch {
    pub touch: Touch,
    pub owner: u64,
    pub received: Instant,
}

#[derive(Clone, Debug)]
pub struct VideoFrame {
    pub bytes: Bytes,
    pub serial: u64,
    pub key: bool,
}

pub fn parse_video(bytes: Bytes, serial: u64) -> Result<VideoFrame> {
    ensure!(
        (VIDEO_HEADER + 5..=MAX_FRAME).contains(&bytes.len()),
        "Kích thước video không hợp lệ"
    );
    ensure!(
        bytes[0] == 1 && bytes[1] <= 1 && bytes[2] <= 3 && bytes[3] == 0,
        "Header video không hợp lệ"
    );
    let w = u32::from_be_bytes(bytes[4..8].try_into()?);
    let h = u32::from_be_bytes(bytes[8..12].try_into()?);
    ensure!(
        w > 0 && h > 0 && w <= 8192 && h <= 8192,
        "Kích thước ảnh không hợp lệ"
    );
    ensure!(
        bytes[20..].starts_with(&[0, 0, 0, 1]),
        "Video phải ở định dạng Annex-B"
    );
    Ok(VideoFrame {
        key: bytes[1] == 1,
        bytes,
        serial,
    })
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn invalid_points_and_frame_headers_are_rejected() {
        let t = Touch {
            phase: Phase::Down,
            gesture: "g".into(),
            sequence: 0,
            x: f64::NAN,
            y: 0.5,
            sample_time_us: 0,
            rotation: 0,
        };
        assert!(t.validate().is_err());
        assert!(parse_video(Bytes::from_static(&[0; 25]), 1).is_err());
        let mut b = vec![1, 1, 0, 0];
        b.extend(640_u32.to_be_bytes());
        b.extend(1136_u32.to_be_bytes());
        b.extend(123_u64.to_be_bytes());
        b.extend([0, 0, 0, 1, 0x65]);
        let frame = parse_video(b.into(), 7).unwrap();
        assert!(frame.key);
        assert_eq!(frame.serial, 7);
    }
}
