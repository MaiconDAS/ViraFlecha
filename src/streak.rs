use crate::view::View;
use eframe::egui::*;
#[derive(Default)]
pub struct Streak {
    count: usize,
    last: f64,
}
impl Streak {
    const WINDOW: f64 = 4.0;
    fn remaining(&self, now: f64) -> f32 {
        (1. - (now - self.last) / Self::WINDOW).clamp(0., 1.) as f32
    }

    pub fn tap(&mut self, now: f64, success: bool) {
        self.count = if !success {
            0
        } else if self.remaining(now) > 0. {
            self.count + 1
        } else {
            1
        };
        self.last = now;
    }
    pub fn paint(&self, v: &View, at: Pos2, width: f32, k: f32) -> bool {
        let age = (v.now - self.last) as f32;
        let remaining = self.remaining(v.now);
        if self.count < 3 || remaining == 0. || width < 86. * k {
            return false;
        }
        let pulse = (1. - age / 0.19).max(0.);
        let c = if self.count >= 10 { v.orange } else { v.mint };
        let fade = (remaining * Self::WINDOW as f32 * 4.).clamp(0., 1.);
        let c = c.gamma_multiply(fade);
        let label = format!("{}  ×{}", v.t("chainLabel"), self.count);
        let w = width.min(152. * k);
        v.text(at - vec2(0., 2. * k), w, (15. + 3. * pulse) * k, c, label);
        let line =
            Rect::from_center_size(at + vec2(0., 10. * k), vec2(w * 0.60, (1.4 * k).max(1.)));
        v.fill(line, c.gamma_multiply(0.12), 1.);
        let mut fill = line;
        fill.max.x = fill.left() + line.width() * remaining;
        v.fill(fill, c.gamma_multiply(0.58), 1.);
        v.ctx
            .request_repaint_after(std::time::Duration::from_millis(if pulse > 0. {
                16
            } else {
                33
            }));
        true
    }
}
#[test]
fn streak_counts_only_successful_taps() {
    let mut s = Streak::default();
    for t in [2., 2.3, 3.5] {
        s.tap(t, true);
    }
    assert_eq!(s.count, 3);
    s.tap(3.6, false);
    assert_eq!(s.count, 0);
    s.tap(4., true);
    s.tap(6., true);
    assert_eq!(s.count, 2);
    s.tap(10., true);
    assert_eq!(s.count, 1);
}
#[test]
fn countdown_refills_and_expires() {
    let mut s = Streak::default();
    for t in [1., 4., 7.] {
        s.tap(t, true);
    }
    assert_eq!(s.count, 3);
    assert_eq!(s.remaining(9.), 0.5);
    s.tap(10.99, true);
    assert_eq!(s.count, 4);
    assert_eq!(s.remaining(10.99), 1.);
    assert_eq!(s.remaining(15.), 0.);
    s.tap(15., true);
    assert_eq!(s.count, 1);
}
