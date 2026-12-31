//! Render preferences belong to the device, not the player profile.
#[derive(Clone, Copy, Default, Debug, PartialEq, Eq)]
#[repr(u8)]
pub enum Quality {
    Economy,
    #[default]
    Balanced,
    Native,
}
impl Quality {
    #[cfg(any(target_os = "android", test))]
    pub fn load(value: u8) -> Self {
        match value {
            0 => Self::Economy,
            2 => Self::Native,
            _ => Self::Balanced,
        }
    }
    #[cfg(any(target_os = "android", test))]
    pub fn interval(self) -> Option<std::time::Duration> {
        let hz = match self {
            Self::Economy => 30,
            Self::Balanced => 60,
            Self::Native => return None,
        };
        Some(std::time::Duration::from_nanos(1_000_000_000 / hz))
    }
    pub fn particles(self, base: usize) -> usize {
        match self {
            Self::Economy => base / 3,
            Self::Balanced => base * 2 / 3,
            Self::Native => base,
        }
    }
    pub fn samples(self, base: usize) -> usize {
        match self {
            Self::Economy => (base / 2).max(4),
            Self::Balanced | Self::Native => base,
        }
    }
}
#[cfg(any(target_os = "android", test))]
#[derive(Default)]
pub struct Pacer {
    next: Option<std::time::Instant>,
}
#[cfg(any(target_os = "android", test))]
impl Pacer {
    pub fn delay(&mut self, quality: Quality, now: std::time::Instant) -> std::time::Duration {
        let Some(step) = quality.interval() else {
            self.next = None;
            return std::time::Duration::ZERO;
        };
        // Keep a stable cadence across small scheduler delays. Don't catch up after idle.
        let due = self.next.unwrap_or(now);
        let wait = due.saturating_duration_since(now).min(step);
        self.next = Some(
            if now.saturating_duration_since(due) > step / 4 {
                now
            } else {
                due
            } + step,
        );
        wait
    }
}
#[test]
fn profiles_and_deadlines() {
    use std::time::{Duration, Instant};
    for (id, hz) in [(0, 30), (1, 60)] {
        let q = Quality::load(id);
        let mut p = Pacer::default();
        let t = Instant::now();
        let mut now = t;
        for _ in 0..hz {
            let work = Duration::from_millis(3);
            now += p.delay(q, now) + work;
        }
        now += p.delay(q, now);
        assert!(now.duration_since(t).abs_diff(Duration::from_secs(1)) < Duration::from_micros(1));
        assert_eq!(p.delay(q, now + Duration::from_secs(9)), Duration::ZERO);
        assert_eq!(p.delay(Quality::Native, now), Duration::ZERO);
    }
    assert_eq!(Quality::load(255), Quality::Balanced);
    assert_eq!(Quality::Native.interval(), None);
}
