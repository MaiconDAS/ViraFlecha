//! Compact layouts share the desktop game's state, commands and translations.
use crate::{app::*, engine::*, view::*};
use eframe::egui::*;

pub const SYSTEM_THEME: usize = 2;
#[cfg(any(test, target_os = "android"))]
pub fn theme_light(choice: usize, night: impl FnOnce() -> bool) -> bool {
    match choice {
        SYSTEM_THEME => !night(),
        1 => true,
        _ => false,
    }
}
impl App {
    #[cfg(target_os = "android")]
    pub fn choose_theme(&mut self, v: &View) {
        v.panel(340., 396.);
        v.mark(v.pt(0., -152.), 44. * v.k);
        v.label(0., -100., 312., 22., v.fg, v.t("chooseTheme"));
        let choice = self.data.pref[0];
        let selected = if v.button(
            0.,
            -40.,
            288.,
            52.,
            v.t("automatic"),
            choice == SYSTEM_THEME,
        ) {
            Some(SYSTEM_THEME)
        } else if v.button(-74., 53., 140., 52., v.t("light"), choice == 1) {
            Some(1)
        } else if v.button(74., 53., 140., 52., v.t("dark"), choice == 0) {
            Some(0)
        } else {
            None
        };
        v.label(0., 3., 288., 14., v.muted, v.t("deviceTheme"));
        if let Some(value) = selected {
            self.data.pref[0] = value;
            v.ctx.request_repaint();
        }
        if v.button(0., 144., 288., 52., v.t("continue"), true) {
            self.go(Page::Name);
        }
    }

    pub fn touch_hud(
        &self,
        v: &View,
        hover: Option<usize>,
        guide: Option<usize>,
        targets: usize,
    ) -> (bool, bool, bool) {
        let g = &self.game;
        let s = &g.s;
        let a = v.area;
        let k = v.touch_scale();
        let tall = v.portrait();
        let (top, bottom) = v.bars();
        let at = |x: f32, y: f32| a.min + vec2(x, y) * k;
        let w = a.width() / k;
        let h = a.height() / k;
        v.fill(
            Rect::from_min_size(a.min, vec2(a.width(), top)),
            v.panel,
            0.,
        );
        v.fill(
            Rect::from_min_size(at(0., h - bottom / k), vec2(a.width(), bottom)),
            v.panel,
            0.,
        );
        v.mark(at(22., 23.), 25. * k);
        let title = if mode(g.slot) == 0 {
            v.fmt("level", &[s.id])
        } else {
            format!("{} #{}", v.t(mode_key(g.slot)), s.id)
        };
        v.text(
            at(100., 23.),
            117. * k,
            16. * k,
            if g.boss() { v.orange } else { v.fg },
            title,
        );
        let heart = if tall { w / 2. } else { w / 2. - 7. };
        let y = if tall { 62. } else { 23. };
        if g.slot == ZEN {
            v.text(at(heart, y), 82. * k, 23. * k, v.mint, "∞");
        }
        for j in 0..if g.slot == ZEN { 0 } else { 6 } {
            let flash = ((v.now - g.hud_flash[j]) / 0.4) as f32;
            let heal = (0.0..1.).contains(&flash) && j < s.lives;
            v.text(
                at(heart + (j as f32 - 2.5) * 23., y),
                22. * k,
                21. * k,
                if heal {
                    v.power(3)
                } else if j < s.lives {
                    v.red
                } else {
                    v.soft
                },
                "♥",
            );
        }
        if s.shield > 0 {
            v.text(
                at(heart - 99., y),
                48. * k,
                17. * k,
                v.power(2),
                format!("◆ {}", s.shield),
            );
        }
        if s.boost {
            v.text(at(heart + 97., y), 46. * k, 17. * k, v.power(5), "×2");
        }
        for (x, n, label, color) in [
            (w - 136., g.budget(), "moves", v.fg),
            (w - 47., g.left, "arrows", v.mint),
        ] {
            v.counter(
                at(x, 16.),
                82. * k,
                18. * k,
                color,
                n,
                label == "moves" && g.short_on_moves(),
            );
            v.text(
                at(x, 34.),
                80. * k,
                11. * k,
                v.muted,
                v.t(label).to_uppercase(),
            );
        }
        let bar = Rect::from_min_size(at(0., top / k - 3.), vec2(a.width(), 3. * k));
        v.fill(bar, v.soft, 0.);
        let mut done = bar;
        done.max.x -= bar.width() * g.left as f32 / s.cells.len() as f32;
        v.fill(done, if g.boss() { v.orange } else { v.mint }, 0.);
        let c = if self.saved(g.slot, s.id, true).is_some() || g.left == 0 {
            v.mint
        } else {
            v.muted
        };
        let wave = self.feedback(v, bar, k);
        let m = bar.center();
        v.p.line_segment([m, m - Vec2::Y * 12. * k], Stroke::new(1.6 * k, c));
        v.p.add(Shape::convex_polygon(
            vec![
                m - vec2(0., 12.) * k,
                m + vec2(9., -9. + wave) * k,
                m - vec2(0., 6.) * k,
            ],
            c,
            Stroke::NONE,
        ));
        let status = if s.picks > 0 {
            v.fmt("chooseWhite", &[s.picks])
        } else if let Some(i) = guide {
            v.t(if g.b.block(s, i, false).is_some() {
                "blocked"
            } else {
                "open"
            })
            .to_string()
        } else if let Some(i) = hover.filter(|&i| g.b.pieces[i].power != 0) {
            if g.b.pieces[i].power == 1 {
                format!("{} +{targets}", v.t("bonus"))
            } else {
                v.t(&format!("skill{}", g.b.pieces[i].power)).to_owned()
            }
        } else {
            v.t("hold").to_string()
        };
        let y = h - 26.;
        #[cfg(target_os = "android")]
        let hand = self.device.hand;
        #[cfg(not(target_os = "android"))]
        let hand = 0usize;
        let one = hand != 0;
        let status_x = if tall {
            w / 2.
        } else if hand == 1 {
            (w + 318.) / 2.
        } else if hand == 2 {
            (w - 318.) / 2.
        } else {
            w / 2. + 55.
        };
        let status_pos = at(status_x, if tall { h - 65. } else { y });
        let status_w = if tall {
            a.width() - 24. * k
        } else {
            a.width() - 360. * k
        };
        if s.picks > 0
            || guide.is_some()
            || hover.is_some_and(|i| g.b.pieces[i].power != 0)
            || !self.streak.paint(v, status_pos, status_w, k)
        {
            v.text(
                status_pos,
                status_w,
                13. * k,
                if s.picks > 0 { v.power(4) } else { v.ink },
                status,
            );
        }
        let button = |x: f32, title: &str, on: bool| {
            let r = Rect::from_center_size(at(x, y), vec2(if one { 80. } else { 99. }, 48.) * k);
            let hot = v.hot(r);
            v.fill(
                r.shrink(2. * k),
                if on {
                    v.mint
                } else if hot {
                    v.soft
                } else {
                    v.tile
                },
                11.,
            );
            v.text(
                r.center(),
                if one { 74. } else { 88. } * k,
                15. * k,
                if on { v.bg } else { v.fg },
                title,
            );
            hot && v.click
        };
        let x = |offset: f32| if hand == 2 { w - offset } else { offset };
        let quit = button(if one { x(216.) } else { 58. }, v.t("exit"), false);
        let grid = button(
            if one { x(132.) } else { w - 58. },
            v.t("grid"),
            self.data.pref[7] != 0,
        );
        let reset = button(
            if one {
                x(48.)
            } else if tall {
                w / 2.
            } else {
                170.
            },
            &format!(
                "{}  {:.0}%",
                if cfg!(target_os = "android") && (s.zoom - 1.).abs() < 0.01 && s.pan == [0.; 2] {
                    "+"
                } else {
                    "⟲"
                },
                s.zoom * 100.
            ),
            false,
        );
        (quit, grid, reset)
    }
    pub fn touch_home(&mut self, v: &View) {
        let p = &self.data;
        let id = p.level;
        let a = METRICS[id - 1];
        v.panel(350., 550.);
        v.mark(v.pt(-79., -222.), 38. * v.k);
        v.label(26., -222., 160., 26., v.fg, "ViraFlecha");
        v.fill(v.rect(0., -178., 296., 1.), v.soft, 0.);
        v.label(
            0.,
            -151.,
            280.,
            15.,
            v.mint,
            format!("{}   /   200", v.fmt("chapter", &[id.div_ceil(10)])),
        );
        v.label(
            0.,
            -111.,
            284.,
            29.,
            if id % 10 == 0 { v.orange } else { v.fg },
            v.fmt("level", &[id]),
        );
        for i in 0..10 {
            let x = (i as f32 - 4.5) * 29.;
            let active = (id - 1) % 10;
            v.fill(
                v.rect(x, -69., 24., if i == active { 10. } else { 6. }),
                if i == active {
                    v.mint
                } else if i < active {
                    v.mint.gamma_multiply(0.6)
                } else {
                    v.soft
                },
                3.,
            );
            if i == 9 {
                v.crown(v.pt(x, -84.), 7. * v.k, v.orange)
            }
        }
        v.label(
            0.,
            -38.,
            300.,
            14.,
            v.ink,
            format!(
                "{} {}   •   {} {}/100",
                a[8],
                v.t("arrows"),
                v.t("rating"),
                a[2]
            ),
        );
        v.label(
            0.,
            -13.,
            300.,
            14.,
            v.muted,
            if let Some(run) = &p.runs[0] {
                format!(
                    "{}   •   {} {}",
                    clock(run.elapsed),
                    run.left(),
                    v.t("arrows")
                )
            } else {
                v.fmt("limit", &[a[8] - a[4]])
            },
        );
        let play = v.button(
            0.,
            37.,
            296.,
            50.,
            v.t(if p.runs[..2].iter().any(Option::is_some) {
                "continue"
            } else {
                "start"
            }),
            true,
        );
        let extra = v.button(76., 97., 144., 48., v.t("extras"), false);
        let free = v.button(-76., 97., 144., 48., v.t("free"), false);
        let map = v.button(
            -76.,
            158.,
            144.,
            48.,
            format!("★  {}", v.t("stages")),
            false,
        );
        let profile = v.button(76., 158., 144., 48., v.t("profile"), false);
        let settings = v.button(0., 218., 296., 48., v.t("settings"), false);
        if map {
            self.chosen = id;
            self.go(Page::Map)
        } else if play || v.enter {
            self.request(0, id)
        } else if extra {
            self.chosen = self.data.level;
            self.tab = 0;
            self.go(Page::Extras)
        } else if free {
            self.go(Page::Free)
        } else if profile {
            self.go(Page::Profile)
        } else if settings {
            self.tab = 0;
            self.go(Page::Settings)
        }
    }
    pub fn touch_map(&mut self, v: &View) {
        v.panel(354., 590.);
        self.jump_stage(v, 78., 259., 146., 43.);
        let mut ch = (self.chosen - 1) / 10;
        if v.button(-125., -260., 56., 46., "‹", false) {
            ch = ch.saturating_sub(1);
            self.chosen = ch * 10 + 1
        }
        if v.button(125., -260., 56., 46., "›", false) {
            ch = (ch + 1).min(199);
            self.chosen = ch * 10 + 1
        }
        if v.button(0., -260., 177., 46., v.fmt("chapter", &[ch + 1]), false) {
            self.back = Page::Map;
            self.go(Page::Awards);
            return;
        }
        let rail = v.rect(0., -215., 300., 36.);
        if v.hot(rail) && v.ctx.input(|i| i.pointer.primary_down()) {
            ch = (((v.mouse.x - rail.left()) / rail.width() * 200.) as usize).min(199);
            self.chosen = ch * 10 + 1;
        }
        v.fill(v.rect(0., -215., 300., 5.), v.soft, 3.);
        v.p.circle_filled(
            v.pt(-148. + ch as f32 * 296. / 199., -215.),
            8. * v.k,
            v.mint,
        );
        let (stars, _) = self.data.chapter_score(ch * 10 + 1);
        v.label(
            0.,
            -184.,
            304.,
            15.,
            v.mint,
            self.chapter_label(v, ch * 10 + 1),
        );
        let bar = v.rect(0., -166., 300., 4.);
        v.fill(bar, v.soft, 2.);
        if stars > 0 {
            let mut fill = bar;
            fill.max.x = bar.left() + bar.width() * stars as f32 / 30.;
            v.fill(fill, v.orange, 2.);
        }
        for i in 0usize..10 {
            let id = ch * 10 + i + 1;
            let x = if i % 2 == 0 { -78. } else { 78. };
            let y = -133. + i.div_euclid(2) as f32 * 53.;
            let open = id <= self.data.top || id == self.data.level;
            let r = v.rect(x, y, 146., 48.);
            let hot = v.hot(r);
            if hot && v.click {
                self.chosen = id
            }
            v.fill(
                r,
                if self.chosen == id {
                    v.mint
                } else if hot {
                    v.soft
                } else {
                    v.tile
                },
                12.,
            );
            let fg = if self.chosen == id {
                v.bg
            } else if open {
                v.fg
            } else {
                v.muted
            };
            v.label(x, y - 9., 100., 17., fg, id);
            if i == 9 {
                v.crown(v.pt(x + 47., y - 8.), 7. * v.k, v.orange)
            }
            v.label(
                x,
                y + 11.,
                130.,
                12.,
                fg,
                if let Some(m) = self.data.book.get(&id) {
                    format!("{}{}", "★".repeat(m.0), "☆".repeat(3 - m.0))
                } else if id == self.data.level {
                    v.t("current").into()
                } else if open {
                    "✓".into()
                } else {
                    v.t("locked").into()
                },
            );
        }
        let id = self.chosen;
        let open = id <= self.data.top || id == self.data.level;
        if let Some(&(stars, moves, time)) = self.data.book.get(&id) {
            v.label(
                0.,
                130.,
                302.,
                16.,
                v.fg,
                format!(
                    "{}    ·    {}   {stars}/3 ★",
                    v.fmt("level", &[id]),
                    v.t("bestStars")
                ),
            );
            v.label(
                0.,
                155.,
                302.,
                14.,
                v.ink,
                format!(
                    "{}  {}    ·    {} {}",
                    v.t("record"),
                    clock(time),
                    moves,
                    v.t("moves")
                ),
            );
        } else {
            let a = METRICS[id - 1];
            v.label(
                0.,
                130.,
                300.,
                15.,
                v.fg,
                format!(
                    "{} {}   •   {} {}/100",
                    a[8],
                    v.t("arrows"),
                    v.t("rating"),
                    a[2]
                ),
            );
            v.label(
                0.,
                155.,
                300.,
                14.,
                v.muted,
                format!(
                    "{} {}   •   {} {}",
                    a[3],
                    v.t("layers"),
                    v.t("moves"),
                    a[8] - a[4]
                ),
            );
        }
        if v.button(
            0.,
            201.,
            302.,
            48.,
            v.t(if !open {
                "locked"
            } else if id <= self.data.top {
                "replay"
            } else {
                "continue"
            }),
            open,
        ) && open
        {
            self.request(if id <= self.data.top { 4 } else { 0 }, id)
        } else if v.button(-78., 259., 146., 43., v.t("back"), false) || v.esc {
            self.go(Page::Home)
        }
    }
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn auto_tracks_system_and_manual_is_fixed() {
        for night in [true, false] {
            assert_eq!(theme_light(SYSTEM_THEME, || night), !night);
            assert!(theme_light(1, || night));
            assert!(!theme_light(0, || night));
        }
    }
    #[test]
    fn mobile_theme_survives_save() {
        let mut p = crate::save::Profile::default();
        p.name = "Teste".into();
        p.pref[0] = SYSTEM_THEME;
        assert_eq!(
            crate::save::Profile::decode(&p.encode()).unwrap().pref[0],
            SYSTEM_THEME
        );
    }
}
