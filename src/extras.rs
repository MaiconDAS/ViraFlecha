use crate::{
    app::{App, Page},
    engine::*,
    save::today,
    view::*,
};
use chrono::Utc;
use eframe::egui::*;
fn day() -> usize {
    Utc::now().timestamp() as usize / 86400
}
const RANKS: [usize; 5] = [0, 10, 100, 500, 1400];
fn accent(i: usize, light: bool) -> C {
    rgb(if light {
        [0x007767, 0x13569a, 0x8a3085, 0x98401c, 0x685100]
    } else {
        [0x55ebc5, 0x72caff, 0xe4acff, 0xff987f, 0xffd565]
    }[i])
}
impl App {
    pub fn daily(&mut self) {
        let d = day();
        if d != self.data.plus.daily {
            self.data.plus.daily = d;
            self.data.plus.daily_time = 0.;
            self.data.runs[10..12].fill(None);
        }
        self.request(DAILY, daily_id(d))
    }
    pub fn decorate(&self, v: &mut View) {
        let a = &self.data.plus;
        v.reduced = a.reduced;
        v.symbols = a.symbols;
        if a.accent > 0 {
            v.mint = accent(a.accent, v.light);
            v.ink = v.ink.lerp_to_gamma(v.mint, 0.42);
        }
        if matches!(self.page, Page::Play | Page::Confirm) && self.game.boss() {
            let hue = (self.game.s.id as f32 * 0.0618034).fract();
            v.orange = epaint::Hsva::new(
                hue,
                if v.light { 0.88 } else { 0.48 },
                if v.light { 0.32 } else { 1. },
                1.,
            )
            .into();
            v.bg = v.bg.lerp_to_gamma(v.orange, 0.065);
        }
    }
    pub fn extras(&mut self, v: &View) {
        v.panel(364., 554.);
        v.label(-88., -242., 150., 23., v.fg, v.t("extras"));
        if v.esc || v.button(112., -242., 104., 38., v.t("back"), false) {
            self.go(Page::Home);
            return;
        }
        for (i, k) in ["playMore", "record", "closet", "settings"]
            .iter()
            .enumerate()
        {
            if v.button(
                (i as f32 - 1.5) * 84.,
                -188.,
                80.,
                39.,
                v.t(k),
                self.tab == i,
            ) {
                self.tab = i;
                self.sound(3);
            }
        }
        match self.tab {
            0 => {
                let d = day();
                let p = &self.data.plus;
                for y in [-58., 148.] {
                    v.fill(v.rect(0., y, 328., 192.), v.tile, 18.);
                }
                v.label(0., -124., 300., 22., v.fg, v.t("daily"));
                v.label(
                    0.,
                    -91.,
                    300.,
                    15.,
                    v.muted,
                    format!("{} UTC   ·   #{:04}", Utc::now().date_naive(), daily_id(d)),
                );
                v.label(
                    0.,
                    -58.,
                    290.,
                    16.,
                    v.mint,
                    format!(
                        "{}   ·   {}   /   {}  {}",
                        v.t("record"),
                        if d == p.daily && p.daily_time > 0. {
                            clock(p.daily_time)
                        } else {
                            "—".into()
                        },
                        p.daily_wins,
                        v.t("wins")
                    ),
                );
                v.label(0., 85., 300., 22., v.fg, v.t("zen"));
                v.label(0., 120., 300., 16., v.muted, v.t("calm"));
                v.label(
                    0.,
                    153.,
                    300.,
                    15.,
                    v.mint,
                    format!("{}   ·   {}", v.t("wins"), p.zen_wins),
                );
                if v.button(
                    0.,
                    -4.,
                    260.,
                    45.,
                    v.t(if d == p.daily && self.data.runs[10].is_some() {
                        "continue"
                    } else {
                        "playMore"
                    }),
                    true,
                ) {
                    self.daily()
                }
                let run = self.data.runs[12].as_ref();
                if v.button(
                    0.,
                    207.,
                    260.,
                    45.,
                    v.t(if run.is_some() {
                        "continue"
                    } else {
                        "playMore"
                    }),
                    true,
                ) {
                    self.request(
                        ZEN,
                        run.map_or_else(|| rand::random::<usize>() % 1500 + 1, |s| s.id),
                    )
                }
            }
            1 => {
                let max = self.data.level.max(self.data.top);
                self.chosen = self.chosen.clamp(1, max);
                for (x, sign) in [(-140., -1), (140., 1)] {
                    if v.button(x, -124., 46., 42., if sign < 0 { "‹" } else { "›" }, false) {
                        self.chosen = (self.chosen as i32 + sign).clamp(1, max as i32) as usize;
                    }
                }
                let id = self.chosen;
                v.label(0., -124., 205., 22., v.fg, v.fmt("level", &[id]));
                let r = self.data.plus.records.get(&id).copied().unwrap_or_default();
                let b = self.data.book.get(&id);
                for (i, (key, value)) in [
                    ("stars", b.map(|t| "★".repeat(t.0))),
                    ("time", b.map(|t| clock(t.2))),
                    ("moves", b.map(|t| t.1.to_string())),
                    ("misses", r[1].checked_sub(1).map(|x| x.to_string())),
                    ("streak", Some(r[2].to_string())),
                    ("attempts", Some(r[0].to_string())),
                ]
                .iter()
                .enumerate()
                {
                    let y = -77. + i as f32 * 32.;
                    v.label(-65., y, 185., 15., v.muted, v.t(key));
                    v.label(98., y, 112., 17., v.mint, value.as_deref().unwrap_or("—"));
                }
                v.label(
                    0.,
                    120.,
                    320.,
                    14.,
                    v.fg,
                    format!("{}   ·   {}", v.t("week"), v.t("wins")),
                );
                let week = [6, 5, 4, 3, 2, 1, 0]
                    .map(|n| self.data.days.get(&(today() - n)).map_or(0, |d| d.n[7]));
                for (i, n) in week.into_iter().enumerate() {
                    let h = 2. + 30. * n as f32 / (*week.iter().max().unwrap()).max(1) as f32;
                    let x = (i as f32 - 3.) * 42.;
                    v.fill(v.rect(x, 190. - h / 2., 31., h), v.mint, 3.);
                    v.label(x, 178. - h, 36., 12., v.muted, n);
                }
                if v.button(
                    0.,
                    231.,
                    300.,
                    44.,
                    v.t(if id <= self.data.top {
                        "replay"
                    } else {
                        "playMore"
                    }),
                    true,
                ) {
                    self.request(if id <= self.data.top { 4 } else { 0 }, id)
                }
            }
            2 => {
                v.label(
                    0.,
                    -140.,
                    324.,
                    19.,
                    v.fg,
                    format!(
                        "{}   ·   {}",
                        self.data.name,
                        v.t(&format!("rank{}", self.data.plus.title))
                    ),
                );
                for (i, n) in RANKS.into_iter().enumerate() {
                    let y = -97. + i as f32 * 42.;
                    let ok = self.data.top >= n;
                    let r = v.rect(-133., y, 50., 36.);
                    v.fill(
                        r,
                        if self.data.plus.accent == i {
                            v.fg
                        } else {
                            v.tile
                        },
                        10.,
                    );
                    v.p.circle_filled(r.center(), 11. * v.k, accent(i, v.light));
                    if ok && v.hot(r) && v.click {
                        self.data.plus.accent = i;
                        self.persist();
                    }
                    if v.button(
                        28.,
                        y,
                        256.,
                        36.,
                        if ok {
                            v.t(&format!("rank{i}")).to_owned()
                        } else {
                            format!("{} · {}", v.t(&format!("rank{i}")), v.fmt("level", &[n]))
                        },
                        self.data.plus.title == i,
                    ) && ok
                    {
                        self.data.plus.title = i;
                        self.persist()
                    }
                }
                for i in 0..2 {
                    let x = -82. + 164. * i as f32;
                    self.sample(v, x, 136., 15 + i, v.ink, 0);
                    let n = 1600 + i * 400;
                    if v.button(
                        x,
                        180.,
                        154.,
                        38.,
                        v.fmt("level", &[n]),
                        self.data.pref[9] == 15 + i,
                    ) && self.data.top >= n
                    {
                        self.data.pref[9] = 15 + i;
                        self.persist()
                    }
                }
                let flags = self.data.plus.secrets;
                v.label(
                    0.,
                    232.,
                    320.,
                    16.,
                    v.mint,
                    format!(
                        "{}   ·   {}    {}    {}",
                        v.t("secret"),
                        if flags & 1 != 0 { "×25" } else { "?" },
                        if flags & 2 != 0 { "×7" } else { "?" },
                        if flags & 4 != 0 { "♛ ★★★" } else { "?" }
                    ),
                );
            }
            _ => {
                for (i, key) in ["motion", "symbols"].into_iter().enumerate() {
                    let on = if i == 0 {
                        self.data.plus.reduced
                    } else {
                        self.data.plus.symbols
                    };
                    if v.button(0., -124. + 50. * i as f32, 318., 42., v.t(key), on) {
                        if i == 0 {
                            self.data.plus.reduced = !on
                        } else {
                            self.data.plus.symbols = !on
                        }
                        self.persist()
                    }
                }
                for n in 1..=6 {
                    v.label((n as f32 - 3.5) * 48., -28., 42., 19., v.power(n), n);
                }
                v.label(0., 15., 302., 19., v.fg, v.t("volume"));
                for (i, key) in ["arrows", "abilities", "uiAudio"].into_iter().enumerate() {
                    let y = 72. + 70. * i as f32;
                    let val = self.data.plus.volumes[i];
                    v.label(0., y - 15., 192., 16., v.muted, v.t(key));
                    v.label(0., y + 11., 170., 18., v.fg, format!("{val}%"));
                    for (x, d) in [(-129., -10), (129., 10)] {
                        if v.button(x, y, 52., 44., if d < 0 { "−" } else { "+" }, false) {
                            self.data.plus.volumes[i] = (val as i32 + d).clamp(0, 100) as usize;
                            self.persist();
                            self.sound([0, 2, 3][i]);
                        }
                    }
                }
            }
        }
    }
}
impl App {
    pub fn feedback(&self, v: &View, bar: Rect, k: f32) -> f32 {
        if self.game.boss() {
            for n in 1..10 {
                v.fill(
                    Rect::from_center_size(
                        pos2(bar.left() + bar.width() * n as f32 * 0.1, bar.center().y),
                        vec2(k * 2., bar.height()),
                    ),
                    v.bg,
                    0.,
                );
            }
        }
        if v.reduced {
            return 0.;
        }
        let shield = (v.now - self.shield_at) as f32;
        if (0.0..0.42).contains(&shield) {
            let a = shield / 0.42;
            let center = bar.center() - Vec2::Y * 26. * k;
            let points = [
                (0., -1.),
                (0.83, -0.6),
                (0.68, 0.48),
                (0., 1.),
                (-0.68, 0.48),
                (-0.83, -0.6),
            ]
            .map(|(x, y)| center + vec2(x, y) * (11. + a * 21.) * k);
            v.p.add(Shape::closed_line(
                points.to_vec(),
                Stroke::new(k * 2., v.power(2).gamma_multiply(1. - a)),
            ));
            v.ctx.request_repaint();
        }
        let t = (v.now - self.flag_at) as f32 / 0.75;
        if (0.0..1.).contains(&t) {
            v.ctx.request_repaint();
            (t * 15.).sin() * (1. - t) * 5.
        } else {
            0.
        }
    }
}
