use crate::protocol::{Phase, QueuedTouch, Touch};
use anyhow::{Result, bail, ensure};
use std::{collections::VecDeque, sync::Mutex, time::Instant};
use tokio::sync::Notify;

#[derive(Default)]
struct State {
    queue: VecDeque<QueuedTouch>,
    active: Option<(u64, String, u32, Touch)>,
    closed: bool,
    coalesced: u64,
}
#[derive(Default)]
pub struct Mailbox {
    state: Mutex<State>,
    notify: Notify,
}

impl Mailbox {
    pub fn push(&self, owner: u64, touch: Touch) -> Result<()> {
        touch.validate()?;
        let mut s = self.state.lock().unwrap();
        ensure!(!s.closed, "Phiên điều khiển đã đóng");
        if touch.phase == Phase::Down {
            ensure!(
                s.active.is_none(),
                "iPhone đang có contact từ một phiên khác"
            );
        } else {
            let Some((held_owner, gesture, sequence, _)) = &s.active else {
                bail!("Chưa có DOWN")
            };
            ensure!(
                *held_owner == owner && gesture == &touch.gesture && touch.sequence > *sequence,
                "Sai gesture hoặc thứ tự sự kiện"
            );
        }
        if s.queue.len() >= 64 {
            bail!("Queue điều khiển quá tải; hủy gesture rồi kết nối lại");
        }
        let event = QueuedTouch {
            touch: touch.clone(),
            owner,
            received: Instant::now(),
        };
        if touch.phase == Phase::Move
            && s.queue.back().is_some_and(|p| {
                p.owner == owner && p.touch.gesture == touch.gesture && p.touch.phase == Phase::Move
            })
        {
            *s.queue.back_mut().unwrap() = event;
            s.coalesced += 1;
        } else {
            s.queue.push_back(event);
        }
        s.active = if matches!(touch.phase, Phase::Up | Phase::Cancel) {
            None
        } else {
            Some((owner, touch.gesture.clone(), touch.sequence, touch))
        };
        drop(s);
        self.notify.notify_one();
        Ok(())
    }

    pub fn cancel_owner(&self, owner: u64) {
        let mut s = self.state.lock().unwrap();
        // Drop unsent DOWN/MOVE/UP before releasing the contact already in flight.
        let last = s
            .active
            .as_ref()
            .filter(|p| p.0 == owner)
            .map(|p| p.3.clone())
            .or_else(|| {
                s.queue
                    .iter()
                    .rev()
                    .find(|p| p.owner == owner)
                    .map(|p| p.touch.clone())
            });
        s.queue.retain(|p| p.owner != owner);
        if s.active.as_ref().is_some_and(|p| p.0 == owner) {
            s.active = None;
        }
        if let Some(mut touch) = last {
            touch.phase = Phase::Cancel;
            touch.sequence = touch.sequence.saturating_add(1);
            s.queue.push_back(QueuedTouch {
                touch,
                owner,
                received: Instant::now(),
            });
        }
        drop(s);
        self.notify.notify_one();
    }

    pub fn close(&self) {
        let mut s = self.state.lock().unwrap();
        s.closed = true;
        s.queue.clear();
        s.active = None;
        drop(s);
        self.notify.notify_one();
    }
    pub fn coalesced(&self) -> u64 {
        self.state.lock().unwrap().coalesced
    }
    pub async fn next(&self) -> Option<QueuedTouch> {
        loop {
            let notified = self.notify.notified();
            {
                let mut s = self.state.lock().unwrap();
                if let Some(event) = s.queue.pop_front() {
                    return Some(event);
                }
                if s.closed {
                    return None;
                }
            }
            notified.await;
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    fn sample(phase: Phase, sequence: u32) -> Touch {
        Touch {
            phase,
            sequence,
            gesture: "one".into(),
            x: sequence.min(100) as f64 / 100.0,
            y: 0.5,
            sample_time_us: sequence as u64 * 16000,
            rotation: 0,
        }
    }
    #[tokio::test]
    async fn newest_move_precedes_up_without_crossing_gesture_boundaries() {
        let q = Mailbox::default();
        q.push(1, sample(Phase::Down, 0)).unwrap();
        for n in 1..=100 {
            q.push(1, sample(Phase::Move, n)).unwrap();
        }
        q.push(1, sample(Phase::Up, 101)).unwrap();
        assert_eq!(q.next().await.unwrap().touch.phase, Phase::Down);
        assert_eq!(q.next().await.unwrap().touch.sequence, 100);
        assert_eq!(q.next().await.unwrap().touch.phase, Phase::Up);
        assert_eq!(q.coalesced(), 99);
    }
    #[tokio::test]
    async fn disconnect_cancels_unsent_press_and_other_owners_cannot_move_it() {
        let q = Mailbox::default();
        q.push(1, sample(Phase::Down, 0)).unwrap();
        assert!(q.push(2, sample(Phase::Move, 1)).is_err());
        q.cancel_owner(1);
        assert_eq!(q.next().await.unwrap().touch.phase, Phase::Cancel);
        assert!(q.push(1, sample(Phase::Move, 2)).is_err());
    }
}
