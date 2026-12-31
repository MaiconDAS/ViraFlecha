//! The same distance sampler drives previews and the moving tail on the board.
use crate::{app::App, render::arrow, view::*};
use eframe::egui::*;
pub const LEVELS: [usize; 11] = [0, 0, 10, 60, 150, 350, 750, 1250, 1800, 1900, 2000];
pub const NAMES: [&str; 11] = [
    "trailOff",
    "dew",
    "pulseTrail",
    "comet",
    "ember",
    "prism",
    "orbit",
    "aurora",
    "eclipse",
    "nova",
    "halo",
];
pub fn available(top: usize) -> usize {
    LEVELS.partition_point(|&x| x <= top)
}
fn palette(i: usize, light: bool) -> (C, C) {
    let colors = if light {
        [
            (0, 0),
            (0x037d74, 0x0e9387),
            (0x007ab2, 0x075ea0),
            (0x6440be, 0xa451d4),
            (0xb74225, 0xca7100),
            (0xb52470, 0x6636af),
            (0x154eac, 0x038878),
            (0x086d8f, 0x813ec3),
            (0xa46200, 0x9e3866),
            (0x015c99, 0x954193),
            (0x9e6100, 0x826200),
        ]
    } else {
        [
            (0, 0),
            (0x55ebc5, 0x80f5e4),
            (0x52d6ff, 0x6e94ff),
            (0xc195ff, 0x958aff),
            (0xff9556, 0xffce76),
            (0xff80b7, 0xbc90ff),
            (0x82a9ff, 0x83ffe1),
            (0x50efcb, 0xba88ff),
            (0xffdc83, 0xff92b1),
            (0x64d9ff, 0xc496ff),
            (0xffc069, 0xfff4ad),
        ]
    };
    let (a, b) = colors[i];
    (rgb(a), rgb(b))
}
pub fn draw(
    p: &Painter,
    i: usize,
    light: bool,
    quality: crate::performance::Quality,
    cell: f32,
    travel: f32,
    opacity: f32,
    at: impl Fn(f32) -> Pos2,
) {
    if i == 0 || i >= NAMES.len() || travel <= 0. {
        return;
    }
    let (a, b) = palette(i, light);
    let scale = cell.clamp(9., 34.);
    let length = (if i == 1 { 3.4 } else { 4.2 }) * scale / cell;
    // Constant cost per moving arrow, independent of map size and zoom.
    let count = quality.samples(match i {
        2 | 4 | 5 | 8 => 10,
        _ => 26,
    });
    for k in 0..count {
        let u = k as f32 / count as f32;
        let t = travel - u * length;
        if t <= 0. {
            break;
        }
        let start = at(t);
        let end = at((t - length / count as f32).max(0.));
        let tangent = (start - end).normalized();
        let normal = vec2(-tangent.y, tangent.x);
        let f = (1. - u) * opacity;
        let c = if k % 2 == 0 { a } else { b };
        let line = |offset: Vec2, color: C, width: f32| {
            p.line_segment(
                [start + offset, end + offset],
                Stroke::new(width.max(1.15), color.gamma_multiply(f * 0.90)),
            );
        };
        match i {
            1 => line(Vec2::ZERO, a, scale * 0.115 * (1. - u)),
            2 => {
                p.circle_filled(start, scale * (0.09 - 0.055 * u), c.gamma_multiply(f));
            }
            3 => {
                line(Vec2::ZERO, b, scale * 0.18 * (1. - u));
                line(Vec2::ZERO, a, scale * 0.055);
            }
            4 => {
                line(Vec2::ZERO, a, scale * 0.075);
                p.circle_filled(
                    start + normal * scale * 0.15 * (k as f32 * 2.4).sin(),
                    scale * 0.053,
                    b.gamma_multiply(f),
                );
            }
            5 => {
                let x = tangent * scale * 0.14;
                let y = normal * scale * 0.085;
                p.add(Shape::convex_polygon(
                    vec![start - x, start + y, start + x, start - y],
                    c.gamma_multiply(f),
                    Stroke::NONE,
                ));
            }
            6 | 7 => {
                let offset = normal * scale * 0.105 * if i == 6 { 1. } else { (u * 10.).cos() };
                line(offset, a, scale * 0.055);
                line(-offset, b, scale * 0.055);
            }
            8 => {
                if k % 3 == 1 {
                    p.circle_stroke(
                        start,
                        scale * 0.115,
                        Stroke::new(scale * 0.048, a.gamma_multiply(f)),
                    );
                } else {
                    line(Vec2::ZERO, if k % 3 == 0 { a } else { b }, scale * 0.06);
                }
            }
            9 => {
                for side in [-1., 1.] {
                    line(normal * side * u * scale * 0.27, c, scale * 0.065)
                }
            }
            10 => {
                if k % 4 == 0 {
                    p.circle_stroke(
                        start,
                        scale * (0.07 + u * 0.15),
                        Stroke::new(1.4_f32, c.gamma_multiply(f)),
                    );
                }
            }
            _ => {}
        }
    }
}
impl App {
    pub fn trails(&mut self, v: &View) {
        let unlocked = available(self.data.top);
        for i in 0..NAMES.len() {
            let x = 141. * ((i % 4) as f32 - if i >= 8 { 1. } else { 1.5 });
            let y = -103. + 94. * (i / 4) as f32;
            let r = v.rect(x, y, 136., 86.);
            let hot = v.hot(r);
            let selected = self.data.pref[11] == i;
            let locked = i >= unlocked;
            v.fill(
                r,
                if selected {
                    v.mint
                } else if hot {
                    v.muted
                } else {
                    v.soft
                },
                12.,
            );
            v.fill(r.shrink(v.k * 1.4), v.tile, 11.);
            v.label(
                x,
                y - 25.,
                106.,
                15.,
                if selected { v.mint } else { v.fg },
                v.t(NAMES[i]),
            );
            if selected {
                v.label(x + 56., y - 25., 19., 15., v.mint, "✓")
            }
            let offset = if hot && !v.reduced {
                v.ctx.request_repaint();
                ((v.now * 3.6).sin() * 10.) as f32
            } else {
                0.
            };
            let tail = v.pt(x + 18. + offset, y + 2.);
            draw(
                &v.p,
                i,
                v.light,
                v.quality,
                16. * v.k,
                5.,
                if locked && !hot { 0.85 } else { 1. },
                |t| tail - Vec2::X * (5. - t) * 16. * v.k,
            );
            arrow(
                &v.p,
                &[tail, tail + Vec2::X * 37. * v.k],
                Vec2::X,
                19. * v.k,
                if locked && !hot { v.muted } else { v.ink },
                self.data.pref[9],
                v,
                false,
                0,
            );
            if locked {
                v.crown(v.pt(x - 54., y + 25.), 6.5 * v.k, v.orange);
                v.label(
                    x + 8.,
                    y + 25.,
                    102.,
                    12.,
                    v.muted,
                    v.fmt("level", &[LEVELS[i]]),
                );
            } else {
                v.label(
                    x,
                    y + 25.,
                    150.,
                    12.,
                    if selected { v.mint } else { v.muted },
                    v.t(if selected {
                        "equippedTrail"
                    } else {
                        "equipTrail"
                    }),
                );
                if hot && v.click && !selected {
                    self.data.pref[11] = i;
                    self.persist();
                    self.sound(3)
                }
            }
        }
        v.label(
            0.,
            146.,
            550.,
            13.,
            v.muted,
            format!("{}   {}/8", v.t("trails"), unlocked - 1),
        );
    }
}
#[test]
fn milestones() {
    for (i, &level) in LEVELS.iter().enumerate().skip(2) {
        assert_eq!(level % 10, 0);
        assert_eq!(available(level - 1), i);
        assert_eq!(available(level), i + 1);
    }
    assert_eq!(available(2000), NAMES.len());
}
