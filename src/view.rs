use eframe::egui::*;
use std::{collections::HashMap, sync::LazyLock};
pub type C = Color32;
pub fn rgb(c: u32) -> C {
    C::from_rgb((c >> 16) as u8, (c >> 8) as u8, c as u8)
}
pub const LANG: [&str; 10] = [
    "Português",
    "English",
    "简体中文",
    "हिन्दी",
    "Español",
    "العربية",
    "Français",
    "বাংলা",
    "Bahasa Indonesia",
    "اردو",
];
pub const GEMS: [&str; 5] = ["ruby", "emerald", "gold", "diamond", "legend"];
pub fn mode_key(slot: usize) -> &'static str {
    match slot {
        5 => "daily",
        6 => "zen",
        _ => MODES[crate::engine::mode(slot)],
    }
}
pub const MODES: [&str; 4] = ["campaign", "easy", "medium", "hard"];
static WORDS: LazyLock<HashMap<String, [String; 10]>> = LazyLock::new(|| {
    serde_json::from_str(include_str!("../assets/strings.json").trim_start_matches('\u{feff}'))
        .unwrap()
});
pub fn tr(lang: usize, key: &str) -> &'static str {
    WORDS.get(key).map_or("?", |s| s[lang].as_str())
}
pub fn clock(t: f64) -> String {
    let t = t as u64;
    if t >= 3600 {
        format!("{}:{:02}:{:02}", t / 3600, t / 60 % 60, t % 60)
    } else {
        format!("{:02}:{:02}", t / 60, t % 60)
    }
}
pub fn percent(n: usize, d: usize) -> String {
    if d == 0 {
        "—".into()
    } else {
        format!("{:.1}%", 100. * n as f64 / d as f64)
    }
}
pub fn fonts(ctx: &Context) {
    let mut f = FontDefinitions::default();
    let mut bold = Vec::new();
    for (name, path) in [
        ("bold", "segoeuib.ttf"),
        ("main", "segoeui.ttf"),
        ("symbols", "seguisym.ttf"),
        ("east", "msyh.ttc"),
        ("indic", "Nirmala.ttc"),
        ("arabic", "arial.ttf"),
    ] {
        #[cfg(windows)]
        let path = std::path::PathBuf::from(std::env::var_os("WINDIR").unwrap_or_default())
            .join("Fonts")
            .join(path);
        #[cfg(not(windows))]
        let path = std::path::PathBuf::from("/system/fonts").join(match name {
            "bold" => "Roboto-Bold.ttf",
            "main" => "Roboto-Regular.ttf",
            "east" => "NotoSansCJK-Regular.ttc",
            "indic" => "NotoSansDevanagari-Regular.ttf",
            "arabic" => "NotoNaskhArabic-Regular.ttf",
            _ => path,
        });
        if let Ok(bytes) = std::fs::read(path) {
            f.font_data
                .insert(name.into(), FontData::from_owned(bytes).into());
            if name == "bold" {
                bold.push(name.to_owned())
            } else {
                let list = f.families.get_mut(&FontFamily::Proportional).unwrap();
                if name == "main" {
                    list.insert(0, name.into())
                } else {
                    list.push(name.into())
                }
            }
        }
    }
    bold.extend(f.families[&FontFamily::Proportional].clone());
    f.families.insert(FontFamily::Name("bold".into()), bold);
    ctx.set_fonts(f);
}
pub struct View {
    pub ctx: Context,
    pub quality: crate::performance::Quality,
    pub reduced: bool,
    pub symbols: bool,
    pub p: Painter,
    pub area: Rect,
    pub k: f32,
    pub lang: usize,
    pub light: bool,
    pub bg: C,
    pub panel: C,
    pub tile: C,
    pub soft: C,
    pub fg: C,
    pub ink: C,
    pub muted: C,
    pub mint: C,
    pub red: C,
    pub orange: C,
    pub mouse: Pos2,
    pub click: bool,
    pub now: f64,
    pub esc: bool,
    pub enter: bool,
}
impl View {
    pub fn portrait(&self) -> bool {
        self.area.height() > self.area.width()
    }
    pub fn compact(&self) -> bool {
        cfg!(target_os = "android")
            || self.portrait()
            || self.area.width() < 875.
            || self.area.height() < 536.
    }
    pub fn touch_scale(&self) -> f32 {
        let a = self.area;
        if self.portrait() {
            (a.width() / 360.).min(a.height() / 500.).min(1.5)
        } else {
            (a.width() / 600.).min(a.height() / 310.).min(1.45)
        }
    }
    pub fn bars(&self) -> (f32, f32) {
        if !self.compact() {
            return (84. * self.k, 44. * self.k);
        }
        let k = self.touch_scale();
        if self.portrait() {
            (94. * k, 82. * k)
        } else {
            (56. * k, 52. * k)
        }
    }

    pub fn new(ui: &Ui, lang: usize, light: bool, now: f64) -> Self {
        let ctx = ui.ctx().clone();
        let area = ui.max_rect();
        let k = (area.width() / 875.)
            .min(area.height() / 536.)
            .clamp(0.05, 1.75);
        let (mouse, click, esc, enter) = ctx.input(|i| {
            (
                i.pointer
                    .interact_pos()
                    .or_else(|| i.pointer.latest_pos())
                    .unwrap_or(pos2(-100., -100.)),
                i.pointer.primary_clicked(),
                i.key_pressed(Key::Escape),
                i.key_pressed(Key::Enter),
            )
        });
        let palette = if light {
            [
                0xf4f8fa, 0xffffff, 0xe5eff4, 0xccdce6, 0x10233c, 0x284267, 0x4c637b, 0x007462,
                0xc62442, 0xb94a00,
            ]
        } else {
            [
                0x0d1424, 0x111d30, 0x1c2b42, 0x30435d, 0xf4f8ff, 0xbdccf4, 0x9db0cf, 0x55edc6,
                0xff6479, 0xff9b4b,
            ]
        };
        let [bg, panel, tile, soft, fg, ink, muted, mint, red, orange] = palette.map(rgb);
        Self {
            quality: crate::performance::Quality::Native,
            reduced: false,
            symbols: false,
            ctx,
            p: ui.painter().clone(),
            area,
            k,
            lang,
            light,
            bg,
            panel,
            tile,
            soft,
            fg,
            ink,
            muted,
            mint,
            red,
            orange,
            mouse,
            click,
            esc,
            enter,
            now,
        }
    }
    pub fn t(&self, key: &str) -> &'static str {
        tr(self.lang, key)
    }
    pub fn fmt(&self, key: &str, vals: &[usize]) -> String {
        let mut s = self.t(key).to_owned();
        for (i, n) in vals.iter().enumerate() {
            s = s.replace(&format!("{{{i}}}"), &n.to_string())
        }
        s
    }
    pub fn power(&self, n: u8) -> C {
        let a = if self.light {
            [
                0x284267, 0xb94a00, 0x0068be, 0x158035, 0x772fbc, 0x966d00, 0x536579,
            ]
        } else {
            [
                0xbdccf4, 0xff9948, 0x44bbff, 0x72ec83, 0xcc88ff, 0xffde46, 0xffffff,
            ]
        };
        if n == 0 {
            self.ink
        } else {
            rgb(a[n as usize])
        }
    }
    pub fn pt(&self, x: f32, y: f32) -> Pos2 {
        self.area.center() + vec2(x, y) * self.k
    }
    pub fn rect(&self, x: f32, y: f32, w: f32, h: f32) -> Rect {
        Rect::from_center_size(self.pt(x, y), vec2(w, h) * self.k)
    }
    pub fn fill(&self, r: Rect, c: C, round: f32) {
        self.p.rect_filled(r, (round * self.k) as u8, c);
    }
    pub fn label(&self, x: f32, y: f32, w: f32, size: f32, c: C, s: impl ToString) {
        self.text(self.pt(x, y), w * self.k, size * self.k, c, s)
    }
    pub fn counter(&self, pos: Pos2, w: f32, size: f32, color: C, n: usize, warning: bool) {
        if !warning {
            self.text(
                pos,
                w,
                size,
                color,
                if n == usize::MAX {
                    "∞".to_owned()
                } else {
                    n.to_string()
                },
            );
            return;
        }
        let font = FontId::new(size * 1.1, FontFamily::Name("bold".into()));
        let text = n.to_string();
        let width = self
            .p
            .layout_no_wrap(text.clone(), font.clone(), self.red)
            .size()
            .x;
        self.fill(
            Rect::from_center_size(pos, vec2((width + size * 0.9).min(w), size * 1.45)),
            self.red.gamma_multiply(0.13),
            8.,
        );
        self.p
            .text(pos, Align2::CENTER_CENTER, text, font, self.red);
    }
    pub fn text(&self, pos: Pos2, w: f32, size: f32, c: C, s: impl ToString) {
        let s = s.to_string();
        if s.is_empty() {
            return;
        }
        let family = if size >= 14. * self.k {
            FontFamily::Name("bold".into())
        } else {
            FontFamily::Proportional
        };
        let mut font = FontId::new(size, family);
        let width = self.p.layout_no_wrap(s.clone(), font.clone(), c).size().x;
        if width > w {
            font.size *= w / width
        }
        self.p.text(pos, Align2::CENTER_CENTER, s, font, c);
    }
    pub fn panel(&self, w: f32, h: f32) {
        self.fill(self.area, self.bg.gamma_multiply(0.90), 0.);
        let r = self.rect(0., 0., w, h);
        for i in [16., 9., 4.] {
            self.fill(
                r.expand(i * self.k),
                Color32::from_black_alpha(if self.light { 4 } else { 14 }),
                24. + i,
            )
        }
        self.fill(r, self.soft, 24.);
        self.fill(r.shrink(1.), self.panel, 23.);
    }
    pub fn hot(&self, r: Rect) -> bool {
        if r.contains(self.mouse) {
            self.ctx.set_cursor_icon(CursorIcon::PointingHand);
            true
        } else {
            false
        }
    }
    pub fn button(&self, x: f32, y: f32, w: f32, h: f32, s: impl ToString, active: bool) -> bool {
        let r = self.rect(x, y, w, h);
        let hot = self.hot(r);
        let c = match (active, hot) {
            (true, true) => {
                if self.light {
                    rgb(0x005b50)
                } else {
                    rgb(0x85ffdf)
                }
            }
            (true, false) => self.mint,
            (false, true) => self.soft,
            _ => self.tile,
        };
        let bump = if self.reduced {
            0.
        } else {
            self.ctx
                .animate_bool_with_time(Id::new(("pop", x.to_bits(), y.to_bits())), hot, 0.12)
        };
        self.fill(r.expand(bump * 1.6 * self.k), c, 12.);
        self.label(
            x,
            y,
            w - 20.,
            if active { 17. } else { 15. },
            if active { self.bg } else { self.fg },
            s,
        );
        hot && self.click
    }
    pub fn mark(&self, p: Pos2, r: f32) {
        let a = |x, y| p + vec2(x, y) * r;
        let stroke = Stroke::new(r * 0.15, self.mint);
        self.p.line(
            vec![a(-0.39, -0.23), a(-0.09, 0.35), a(0.39, -0.35)],
            stroke,
        );
        self.p
            .line(vec![a(0.02, -0.35), a(0.39, -0.35), a(0.39, 0.04)], stroke);
        self.p.circle_filled(a(0.34, 0.31), r * 0.105, self.orange);
    }
    pub fn crown(&self, p: Pos2, r: f32, c: C) {
        let a = |x, y| p + vec2(x, y) * r;
        for d in [-1., 1.] {
            self.p.add(Shape::convex_polygon(
                vec![a(d, -0.56), a(0., 0.1), a(0., 0.48), a(d * 0.74, 0.48)],
                c,
                Stroke::NONE,
            ));
        }
        self.p.add(Shape::convex_polygon(
            vec![a(-0.55, 0.25), a(0., -0.89), a(0.55, 0.25)],
            c,
            Stroke::NONE,
        ));
        self.p
            .line_segment([a(-0.68, 0.74), a(0.68, 0.74)], Stroke::new(r * 0.21, c));
    }
}
