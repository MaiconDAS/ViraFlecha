use crate::{app::*, engine::*, render::arrow, save::*, view::*};
use eframe::egui::*;
impl App {
    pub fn hud(
        &self,
        v: &View,
        hover: Option<usize>,
        guide: Option<usize>,
        targets: usize,
    ) -> (bool, bool, bool) {
        if v.compact() {
            return self.touch_hud(v, hover, guide, targets);
        }
        let g = &self.game;
        let s = &g.s;
        let a = v.area;
        let k = v.k;
        let x = a.center().x;
        let pt = |dx: f32, y: f32| pos2(a.left() + dx * k, a.top() + y * k);
        let right = |dx: f32, y: f32| pos2(a.right() - dx * k, a.top() + y * k);
        v.fill(Rect::from_min_max(a.min, right(0., 84.)), v.panel, 0.);
        v.mark(pt(36., 39.), 40. * k);
        v.text(pt(118., 39.), 119. * k, 21. * k, v.fg, "ViraFlecha");
        v.fill(
            Rect::from_center_size(pt(261., 39.), vec2(146., 39.) * k),
            v.tile,
            12.,
        );
        v.text(
            pt(261., 39.),
            136. * k,
            15. * k,
            v.fg,
            if mode(g.slot) == 0 {
                v.fmt("level", &[s.id])
            } else {
                format!("{} #{}", v.t(mode_key(g.slot)), s.id)
            },
        );
        if g.boss() {
            v.crown(pt(350., 39.), 10. * k, v.orange)
        }
        let pulse = |i: usize| {
            let t = (v.now - g.hud_flash[i]) / 0.42;
            if (0.0..1.0).contains(&t) {
                v.ctx.request_repaint();
                (std::f32::consts::PI * t as f32).sin()
            } else {
                0.
            }
        };
        if g.slot == ZEN {
            v.text(pt(a.width() / k / 2., 39.), 82. * k, 23. * k, v.mint, "∞");
        }
        for j in 0..if g.slot == ZEN { 0 } else { 6 } {
            let h = if j < s.lives { pulse(j) } else { 0. };
            if h > 0. {
                let m = pos2(x + (j as f32 - 2.5) * 28. * k, pt(0., 39.).y - 18. * k);
                for dir in [Vec2::Y, Vec2::X] {
                    v.p.line_segment(
                        [m - dir * 4. * k, m + dir * 4. * k],
                        Stroke::new(2. * k, v.power(3).gamma_multiply(h)),
                    );
                }
            }
            v.text(
                pos2(x + (j as f32 - 2.5) * 28. * k, pt(0., 39.).y),
                26. * k,
                (24. + 5. * h) * k,
                if h > 0.4 {
                    v.power(3)
                } else if j < s.lives {
                    v.red
                } else {
                    v.soft
                },
                "♥",
            )
        }
        if s.shield > 0 {
            let m = pos2(x + 110. * k, pt(0., 39.).y);
            let k = k * (1. + 0.22 * pulse(6));
            v.p.add(Shape::convex_polygon(
                [
                    (-11., -8.),
                    (0., -13.),
                    (11., -8.),
                    (9., 5.),
                    (0., 13.),
                    (-9., 5.),
                ]
                .map(|(dx, y)| m + k * vec2(dx, y))
                .to_vec(),
                v.power(2),
                Stroke::NONE,
            ));
            v.text(m, 18. * k, 14. * k, v.bg, s.shield);
        }
        if s.boost {
            v.text(
                pos2(x + 154. * k, pt(0., 39.).y),
                44. * k,
                (20. + 6. * pulse(7)) * k,
                v.power(5),
                "×2",
            )
        }
        for (dx, n, color, title) in [
            (196., g.budget(), v.fg, "moves"),
            (79., g.left, v.mint, "arrows"),
        ] {
            v.counter(
                right(dx, 29.),
                100. * k,
                23. * k,
                color,
                n,
                title == "moves" && g.short_on_moves(),
            );
            v.text(
                right(dx, 56.),
                105. * k,
                11. * k,
                v.muted,
                v.t(title).to_uppercase(),
            );
        }
        let bar = Rect::from_min_max(pt(0., 80.), right(0., 84.));
        v.fill(bar, v.tile, 0.);
        v.fill(
            Rect::from_min_max(
                bar.min,
                pos2(
                    a.left() + a.width() * (1. - g.left as f32 / s.cells.len() as f32),
                    bar.bottom(),
                ),
            ),
            if g.boss() { v.orange } else { v.mint },
            0.,
        );
        let flag = if self.saved(g.slot, s.id, true).is_some() || g.left == 0 {
            v.mint
        } else {
            v.muted
        };
        let wave = self.feedback(v, bar, k);
        let mid = bar.center();
        v.p.line_segment([mid, mid - vec2(0., 17. * k)], Stroke::new(2. * k, flag));
        v.p.add(Shape::convex_polygon(
            vec![
                mid - vec2(0., 17. * k),
                mid + vec2(13., -13. + wave) * k,
                mid - vec2(0., 9. * k),
            ],
            flag,
            Stroke::NONE,
        ));
        v.p.circle_filled(mid, 4. * k, flag);
        let y = a.bottom() - 22. * k;
        v.fill(
            Rect::from_center_size(pos2(x, y), vec2(a.width(), 44. * k)),
            v.panel,
            0.,
        );
        let foot = |p: Pos2, title: &str, active: bool| {
            let r = Rect::from_center_size(p, vec2(115., 31.) * k);
            let hot = v.hot(r);
            v.fill(
                r,
                if active {
                    v.mint
                } else if hot {
                    v.soft
                } else {
                    v.tile
                },
                11.,
            );
            v.text(
                p,
                103. * k,
                14. * k,
                if active { v.bg } else { v.fg },
                title,
            );
            hot && v.click
        };
        let quit = foot(pos2(a.left() + 74. * k, y), v.t("exit"), false);
        let grid = foot(
            pos2(a.right() - 74. * k, y),
            &format!("{}  G", v.t("grid")),
            self.data.pref[7] != 0,
        );
        let status = if s.picks > 0 {
            v.fmt("chooseWhite", &[s.picks])
        } else if let Some(i) = guide {
            v.t(if g.b.block(s, i, false).is_some() {
                "blocked"
            } else {
                "open"
            })
            .to_owned()
        } else if let Some(i) = hover.filter(|i| g.b.pieces[*i].power > 0) {
            v.t(&format!("skill{}", g.b.pieces[i].power)).to_owned()
        } else {
            format!(
                "{}   •   {} {}/100",
                if self.saved(g.slot, s.id, true).is_some() {
                    v.t("checkpoint")
                } else {
                    v.t("hold")
                },
                v.t("rating"),
                METRICS[stage_index(mode(g.slot), s.id)][2]
            )
        };
        let width = a.width() - 565. * k;
        if s.picks > 0
            || guide.is_some()
            || hover.is_some_and(|i| g.b.pieces[i].power > 0)
            || !self
                .streak
                .paint(v, pos2(a.left() + 145. * k + width / 2., y), width, k)
        {
            v.text(
                pos2(a.left() + 145. * k + width / 2., y),
                width,
                14. * k,
                if s.picks > 0 { v.power(4) } else { v.ink },
                status,
            );
        }
        let extra = if hover.is_some_and(|i| g.b.pieces[i].power == 1) {
            format!("{} +{targets}", v.t("bonus"))
        } else {
            String::new()
        };
        v.text(
            pos2(a.right() - 330. * k, y),
            172. * k,
            14. * k,
            v.orange,
            extra,
        );
        v.text(
            pos2(a.right() - 190. * k, y),
            77. * k,
            14. * k,
            v.muted,
            format!("{:.0}%", s.zoom * 100.),
        );
        (quit, grid, false)
    }
    pub fn sample(&self, v: &View, x: f32, y: f32, style: usize, c: C, power: u8) {
        let pts = [(-42., 8.), (-8., 8.), (-8., -8.), (38., -8.)].map(|(a, b)| v.pt(x + a, y + b));
        arrow(&v.p, &pts, Vec2::X, v.k * 28., c, style, v, false, power)
    }
    pub fn menu(&mut self, ui: &mut Ui, v: &View) {
        let s =
            (v.area.width() / self.preview.w as f32).max(v.area.height() / self.preview.h as f32);
        let drift = if v.quality != crate::performance::Quality::Economy
            && !v.reduced
            && self.page == Page::Home
            && self.active
            && v.now < 6.
        {
            v.ctx
                .request_repaint_after(std::time::Duration::from_millis(33));
            vec2(0., (v.now * std::f64::consts::PI / 6.).sin() as f32 * 8.)
        } else {
            Vec2::ZERO
        };
        let origin =
            v.area.center() + drift - vec2(self.preview.w as f32, self.preview.h as f32) * s * 0.5;
        for a in &self.preview.pieces {
            let path = a
                .corners
                .iter()
                .map(|j| {
                    origin + vec2((j % self.preview.w) as f32, (j / self.preview.w) as f32) * s
                })
                .collect();
            v.p.line(path, Stroke::new(0.13 * s, v.ink.gamma_multiply(0.42)));
        }
        match self.page {
            Page::Extras => self.extras(v),
            Page::Home => self.home(v),
            #[cfg(target_os = "android")]
            Page::Theme => self.choose_theme(v),
            Page::Name => self.identify(ui, v),
            Page::Settings => self.settings(v),
            Page::Free => self.free(v),
            Page::Resume => self.resume(v),
            Page::Map => self.map(v),
            Page::Profile => self.profile(v),
            Page::Awards => self.awards(v),
            Page::Import => self.confirm_import(v),
            _ => {}
        }
    }
    fn home(&mut self, v: &View) {
        if v.portrait() {
            return self.touch_home(v);
        }
        let id = self.data.level;
        let p = &self.data;
        let stage = stage_index(0, id);
        v.panel(736., 462.);
        v.mark(v.pt(-306., -176.), 51. * v.k);
        v.label(-201., -176., 150., 26., v.fg, "ViraFlecha");
        let map = v.button(
            -33.,
            -174.,
            114.,
            42.,
            format!("★  {}", v.t("stages")),
            false,
        );
        let profile = v.button(87., -174., 105., 42., v.t("profile"), false);
        let settings = v.button(239., -174., 176., 42., v.t("settings"), false);
        v.fill(v.rect(0., -128., 656., 1.), v.soft, 0.);
        let chapter = id.div_ceil(10);
        let boss = id % 10 == 0;
        v.label(
            -204.,
            -96.,
            257.,
            15.,
            v.mint,
            format!("{}   /   200", v.fmt("chapter", &[chapter])),
        );
        v.label(-183., -50., 295., 29., v.fg, v.fmt("level", &[id]));
        if boss {
            v.crown(v.pt(-55., -95.), 11. * v.k, v.orange)
        }
        v.label(
            -182.,
            -13.,
            295.,
            15.,
            if boss { v.orange } else { v.ink },
            if boss {
                boss_name(v, id).to_owned()
            } else {
                v.fmt(
                    "summary",
                    &[
                        self.preview.pieces.len(),
                        self.preview.pieces.iter().filter(|p| p.power > 0).count(),
                    ],
                )
            },
        );
        for j in 0..10 {
            let x = -316. + j as f32 * 30.;
            let active = j == (id - 1) % 10;
            v.fill(
                v.rect(x, 30., 25., if active { 13. } else { 8. }),
                if active {
                    v.mint
                } else if j < (id - 1) % 10 {
                    v.mint.gamma_multiply(0.58)
                } else {
                    v.soft
                },
                5.,
            );
            if j == 9 {
                v.crown(v.pt(x, 13.), 7. * v.k, v.orange)
            }
        }
        v.label(
            -182.,
            65.,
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
                v.fmt("limit", &[self.preview.pieces.len() - METRICS[stage][4]])
            },
        );
        let play = v.button(
            -182.,
            119.,
            295.,
            46.,
            v.t(if p.runs[0].is_some() || p.runs[1].is_some() {
                "continue"
            } else {
                "start"
            }),
            true,
        );
        let extra = v.button(-106., 176., 143., 43., v.t("extras"), false);
        let free = v.button(-258., 176., 143., 43., v.t("free"), false);
        v.fill(v.rect(-5., 42., 1., 297.), v.soft, 0.);
        v.fill(v.rect(179., -49., 334., 128.), v.tile, 16.);
        v.fill(v.rect(179., 115., 334., 169.), v.tile, 16.);
        v.label(84., -94., 123., 13., v.mint, v.t("map"));
        v.label(
            252.,
            -94.,
            158.,
            13.,
            v.orange,
            format!("{} {}/100", v.t("rating"), METRICS[stage][2]),
        );
        v.label(
            180.,
            -2.,
            308.,
            13.,
            v.muted,
            v.fmt("longest", &[self.preview.longest, self.preview.exits]),
        );
        v.label(87., 52., 126., 13., v.mint, v.t("history"));
        v.label(247., 52., 161., 15., v.ink, &p.name);
        for (i, (n, key)) in [
            (self.preview.bends, "turns"),
            (METRICS[stage][3], "layers"),
            (p.pref[1], "wins"),
            (p.pref[2], "perfect"),
            (p.pref[3], "arrowsWon"),
            (p.pref[4], "combo"),
        ]
        .into_iter()
        .enumerate()
        {
            let x = 99. + 160. * (i % 2) as f32;
            let y = [-60., 87., 147.][i / 2];
            v.label(x, y, 135., 22., v.fg, n);
            v.label(x, y + 23., 139., 13., v.muted, v.t(key));
        }
        if map {
            self.chosen = id;
            self.go(Page::Map)
        } else if profile {
            self.go(Page::Profile)
        } else if settings {
            self.tab = 0;
            self.go(Page::Settings)
        } else if extra {
            self.chosen = self.data.level;
            self.tab = 0;
            self.go(Page::Extras)
        } else if free {
            self.go(Page::Free)
        } else if play || v.enter {
            self.request(0, id)
        }
    }
    fn identify(&mut self, ui: &mut Ui, v: &View) {
        let fresh = self.data.name.is_empty();
        v.panel(478., 365.);
        v.mark(v.pt(0., -139.), 47. * v.k);
        v.label(
            0.,
            -88.,
            416.,
            25.,
            v.fg,
            v.t(if fresh {
                "welcomePlayer"
            } else {
                "renamePlayer"
            }),
        );
        v.label(-103., -45., 200., 14., v.ink, v.t("playerName"));
        v.label(
            168.,
            -45.,
            66.,
            13.,
            v.muted,
            format!("{}/24", self.editing.encode_utf16().count()),
        );
        v.fill(v.rect(0., 1., 410., 56.), v.mint, 12.);
        v.fill(v.rect(0., 1., 407., 53.), v.tile, 11.);
        let response = ui.put(
            v.rect(0., 1., 376., 34.),
            TextEdit::singleline(&mut self.editing)
                .font(FontId::proportional(21. * v.k))
                .text_color(v.fg)
                .char_limit(24)
                .frame(false),
        );
        if self.focus {
            response.request_focus();
            self.focus = false
        }
        let valid = valid(&self.editing);
        if (v.button(0., 79., 408., 48., v.t("saveName"), valid) || v.enter) && valid {
            self.data.name = self.editing.trim().into();
            self.persist();
            self.go(if fresh { Page::Home } else { Page::Profile });
        } else if !cfg!(target_os = "android")
            && fresh
            && v.button(0., 137., 408., 39., v.t("importSave"), false)
        {
            self.import(v)
        } else if !fresh && (v.esc || v.button(0., 137., 408., 39., v.t("back"), false)) {
            self.go(Page::Profile)
        }
    }
    fn free(&mut self, v: &View) {
        v.panel(500., 452.);
        v.label(0., -181., 446., 27., v.fg, v.t("free"));
        let n = self.available();
        let mut caption = v.fmt("powersCount", &[n]);
        if n < 6 {
            caption += &format!(
                "   •   {}  {}",
                v.t("newSkill"),
                v.fmt("level", &[UNLOCK[n]])
            )
        }
        v.label(0., -144., 465., 15., v.muted, caption);
        for m in 1..=3 {
            let y = -76. + (m - 1) as f32 * 78.;
            let saved = self.data.runs[m * 2]
                .as_ref()
                .or(self.data.runs[m * 2 + 1].as_ref())
                .map(|s| s.id);
            let r = v.rect(0., y, 413., 66.);
            let hot = v.hot(r);
            let color = [v.mint, v.ink, v.orange][m - 1];
            v.fill(r, if hot { v.soft } else { v.tile }, 14.);
            for j in 0..3 {
                v.fill(
                    v.rect(
                        -184. + j as f32 * 8.,
                        y + 5. - j as f32 * 3.,
                        5.,
                        9. + j as f32 * 6.,
                    ),
                    if j < m { color } else { v.muted },
                    3.,
                );
            }
            v.label(-71., y - 11., 146., 18., color, v.t(MODES[m]));
            if let Some(id) = saved {
                v.label(
                    -55.,
                    y + 13.,
                    182.,
                    14.,
                    v.ink,
                    format!("#{id}  •  {}", v.t("continue")),
                );
                if v.button(124., y, 137., 40., v.t("draw"), false) {
                    self.random(m);
                    return;
                }
                if hot && v.click {
                    self.request(m, id);
                    return;
                }
            } else {
                v.label(
                    19.,
                    y + 14.,
                    334.,
                    13.,
                    v.ink,
                    format!(
                        "{}  •  {}",
                        ["38 × 21", "78 × 37", "106 × 50"][m - 1],
                        v.t(["easyInfo", "mediumInfo", "hardInfo"][m - 1])
                    ),
                );
                if hot && v.click {
                    self.random(m);
                    return;
                }
            }
        }
        v.label(0., 135., 437., 13., v.muted, v.t("random"));
        if v.esc || v.button(0., 175., 200., 41., v.t("back"), false) {
            self.go(Page::Home)
        }
    }
    fn resume(&mut self, v: &View) {
        let (slot, id) = self.request;
        v.panel(568., 442.);
        v.label(
            0.,
            -177.,
            500.,
            24.,
            v.fg,
            format!("{}   •   {}", v.t(mode_key(slot)), v.fmt("level", &[id])),
        );
        let saved = self.saved(slot, id, false);
        let half = self.saved(slot, id, true);
        if let Some(s) = saved.or(half) {
            v.label(
                0.,
                -132.,
                505.,
                16.,
                v.ink,
                format!(
                    "♥ {}    •    {} {}    •    {} {}    •    {}",
                    s.lives,
                    v.t("moves"),
                    if slot == ZEN {
                        "∞".to_owned()
                    } else {
                        s.budget(mode(slot)).to_string()
                    },
                    v.t("arrows"),
                    s.left(),
                    clock(s.elapsed)
                ),
            )
        }
        let play = saved.is_some() && v.button(0., -69., 384., 48., v.t("continue"), true);
        let cp = half.is_some() && v.button(0., -8., 384., 48., v.t("restore"), saved.is_none());
        let reset = v.button(0., 54., 384., 48., v.t("restart"), false);
        v.label(0., 103., 517., 14., v.muted, v.t("resetNote"));
        if play || cp || reset {
            self.start(
                slot,
                id,
                if play {
                    0
                } else if cp {
                    1
                } else {
                    2
                },
            )
        } else if v.esc || v.button(0., 160., 180., 41., v.t("back"), false) {
            self.go(self.back)
        }
    }
    fn header(&mut self, v: &View, title: &str) -> bool {
        v.panel(832., 500.);
        v.label(-246., -210., 273., 24., v.fg, title);
        v.fill(v.rect(0., -182., 768., 1.), v.soft, 0.);
        v.esc || v.button(315., -210., 139., 40., v.t("back"), false)
    }
    fn trophy(&mut self, v: &View) {
        let label = format!(
            "{}   •   ★ {}",
            v.fmt("defeated", &[self.data.pref[10]]),
            self.data.book.values().map(|m| m.0).sum::<usize>()
        );
        if v.button(70., -210., 310., 41., label, false) {
            self.back = self.page;
            self.go(Page::Awards)
        }
    }
    pub(crate) fn chapter_label(&self, v: &View, id: usize) -> String {
        let (stars, count) = self.data.chapter_score(id);
        let mut avg = if count == 0 {
            "—".into()
        } else {
            format!("{:.2}", stars as f64 / count as f64)
        };
        if matches!(v.lang, 0 | 4 | 6 | 8) {
            avg = avg.replace('.', ",");
        }
        format!(
            "{}  ★ {} / 3    ·    {count}/10 {}",
            v.t("chapterAvg"),
            avg,
            v.t("stages")
        )
    }
    pub(crate) fn jump_stage(&mut self, v: &View, x: f32, y: f32, w: f32, h: f32) {
        let next = self.data.next_imperfect(self.chosen);
        if v.button(
            x,
            y,
            w,
            h,
            v.t(if next.is_some() {
                "improveStage"
            } else {
                "current"
            }),
            false,
        ) {
            self.chosen = next.unwrap_or(self.data.level);
            self.sound(3);
        }
    }
    fn map(&mut self, v: &View) {
        if v.portrait() {
            return self.touch_map(v);
        }
        if self.header(v, "") {
            self.go(Page::Home);
            return;
        }
        self.jump_stage(v, -306., -210., 158., 41.);
        let dir = v.ctx.input(|i| {
            if i.key_pressed(Key::ArrowRight) || i.raw_scroll_delta.y < 0. {
                1
            } else if i.key_pressed(Key::ArrowLeft) || i.raw_scroll_delta.y > 0. {
                -1
            } else {
                0
            }
        });
        let mut chapter = (self.chosen - 1) / 10;
        for (i, offset) in [-10, -1, 1, 10].into_iter().enumerate() {
            if v.button(
                [-358., -300., 300., 358.][i],
                -149.,
                51.,
                38.,
                if offset > 0 {
                    format!("+{offset}")
                } else {
                    offset.to_string()
                },
                false,
            ) || dir == offset
            {
                chapter = (chapter as i32 + offset).clamp(0, 199) as usize;
                self.chosen = chapter * 10 + 1
            }
        }
        let rail = v.rect(0., -149., 505., 35.);
        if v.hot(rail) && v.ctx.input(|i| i.pointer.primary_down()) {
            chapter = (((v.mouse.x - rail.left()) / rail.width() * 200.) as usize).min(199);
            self.chosen = chapter * 10 + 1;
        }
        v.fill(v.rect(0., -149., 505., 6.), v.soft, 3.);
        let len = self.data.level.max(self.data.top).div_ceil(10) as f32 * 505. / 200.;
        v.fill(v.rect(-252.5 + len / 2., -149., len, 6.), v.mint, 3.);
        v.p.circle_filled(
            v.pt(-252. + 504. * chapter as f32 / 199., -149.),
            8. * v.k,
            v.orange,
        );
        let (sum, _) = self.data.chapter_score(chapter * 10 + 1);
        if v.button(
            -108.,
            -210.,
            216.,
            41.,
            format!("{}  ·  ★ {sum}/30", v.fmt("chapter", &[chapter + 1])),
            false,
        ) {
            self.back = Page::Map;
            self.go(Page::Awards);
            return;
        }
        v.label(
            120.,
            -210.,
            222.,
            16.,
            v.mint,
            self.chapter_label(v, chapter * 10 + 1),
        );
        for i in 0..10 {
            let id = chapter * 10 + i + 1;
            let x = -310. + 155. * (i % 5) as f32;
            let y = -72. + 84. * (i / 5) as f32;
            let open = id <= self.data.top || id == self.data.level;
            let r = v.rect(x, y, 146., 75.);
            let hot = v.hot(r);
            if hot && v.click {
                self.chosen = id
            }
            v.fill(
                r,
                if self.chosen == id {
                    v.mint
                } else if hot {
                    v.muted
                } else {
                    v.soft
                },
                14.,
            );
            v.fill(r.shrink(2. * v.k), v.tile, 12.);
            v.label(x, y - 14., 114., 20., if open { v.fg } else { v.muted }, id);
            if i == 9 {
                v.crown(v.pt(x + 44., y - 14.), 10. * v.k, v.orange)
            }
            let text = if let Some(m) = self.data.book.get(&id) {
                format!("{}{}", "★".repeat(m.0), "☆".repeat(3 - m.0))
            } else if id == self.data.level {
                v.t("current").into()
            } else if open {
                "✓".into()
            } else {
                v.t("locked").into()
            };
            v.label(
                x,
                y + 15.,
                121.,
                14.,
                if open { v.orange } else { v.muted },
                text,
            );
        }
        let id = self.chosen;
        let a = METRICS[id - 1];
        for (i, key) in ["rating", "layers", "moves", "plans", "decisions", "ties"]
            .iter()
            .enumerate()
        {
            let x = -321. + 128. * i as f32;
            v.label(
                x,
                92.,
                120.,
                19.,
                v.ink,
                format!(
                    "{}{}",
                    if i == 2 { a[8] - a[4] } else { a[2 + i] },
                    ["/100", "", "", "/32", "%", "%"][i]
                ),
            );
            v.label(x, 119., 119., 13., v.muted, v.t(key));
        }
        v.label(
            -129.,
            167.,
            500.,
            17.,
            v.fg,
            format!("{}   •   {} {}", v.fmt("level", &[id]), a[8], v.t("arrows")),
        );
        v.label(
            -129.,
            201.,
            500.,
            14.,
            v.muted,
            if let Some(r) = self.data.book.get(&id) {
                format!(
                    "{}  {}    •    {} {}",
                    v.t("record"),
                    clock(r.2),
                    r.1,
                    v.t("moves")
                )
            } else {
                v.t("estimate").into()
            },
        );
        let open = id <= self.data.top || id == self.data.level;
        if v.button(
            264.,
            184.,
            240.,
            52.,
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
        }
    }
    fn profile(&mut self, v: &View) {
        if self.header(v, "") {
            self.go(Page::Home);
            return;
        }
        if v.button(
            -239.,
            -210.,
            285.,
            42.,
            format!(
                "{}   ·   {}    ✎",
                self.data.name,
                v.t(&format!("rank{}", self.data.plus.title))
            ),
            false,
        ) {
            self.editing = self.data.name.clone();
            self.focus = true;
            self.go(Page::Name);
            return;
        }
        self.trophy(v);
        let p = &self.data;
        let s = &p.stats;
        let n = &s.n;
        let remaining: usize = METRICS[p.level - 1..2000].iter().map(|a| a[8]).sum();
        let estimate = if n[9] == 0 {
            "—".into()
        } else {
            format!("{:.1} h", remaining as f64 * s.course / n[9] as f64 / 3600.)
        };
        let values = [
            clock(s.time),
            if n[7] > 0 {
                clock(s.win / n[7] as f64)
            } else {
                "—".into()
            },
            percent(n[0], n[0] + n[1]),
            format!("{:.1}", 60. * n[0] as f64 / s.time.max(1.)),
            n[3].to_string(),
            n[4].to_string(),
            percent(n[6], n[5]),
            estimate,
        ];
        for (i, title) in [
            "time",
            "average",
            "accuracy",
            "speed",
            "streak",
            "cleared",
            "efficiency",
            "forecast",
        ]
        .iter()
        .enumerate()
        {
            let x = -291. + 194. * (i % 4) as f32;
            let y = -125. + 87. * (i / 4) as f32;
            v.fill(v.rect(x, y, 185., 78.), v.tile, 14.);
            v.label(
                x,
                y - 12.,
                160.,
                21.,
                if i % 4 == 2 { v.mint } else { v.fg },
                &values[i],
            );
            v.label(x, y + 16., 160., 13., v.ink, v.t(title));
        }
        let day = today();
        let mut times = [0.; 14];
        let (mut hits, mut miss) = (0, 0);
        for (i, t) in times.iter_mut().enumerate() {
            if let Some(d) = p.days.get(&(day - i)) {
                *t = d.time;
                if i < 7 {
                    hits += d.n[0];
                    miss += d.n[1];
                }
            }
        }
        let max = times[..7].iter().copied().fold(1., f64::max);
        v.label(-257., 35., 240., 16., v.fg, v.t("week"));
        for i in 0..7 {
            let x = -354. + 67. * i as f32;
            let t = times[6 - i];
            let h = (83. * t / max) as f32;
            v.fill(v.rect(x, 126., 34., 84.), v.soft, 7.);
            if h > 0. {
                v.fill(
                    v.rect(x, 168. - h / 2., 34., h),
                    if i == 6 { v.mint } else { v.ink },
                    6.,
                )
            }
            v.label(
                x,
                69.,
                62.,
                11.,
                v.ink,
                if t > 0. { clock(t) } else { "—".into() },
            );
            v.label(
                x,
                185.,
                60.,
                12.,
                v.muted,
                (chrono::Local::now().date_naive() - chrono::Duration::days((6 - i) as i64))
                    .format("%d/%m"),
            );
        }
        for (i, val) in [
            clock(times[..7].iter().sum()),
            clock(times[7..].iter().sum()),
            percent(hits, hits + miss),
        ]
        .iter()
        .enumerate()
        {
            let y = 44. + 60. * i as f32;
            v.label(
                249.,
                y,
                248.,
                13.,
                v.muted,
                v.t(["week", "previous", "accuracy"][i]),
            );
            v.label(249., y + 22., 248., 18., v.fg, val);
        }
        v.label(0., 222., 750., 13., v.muted, v.t("since"));
    }
    fn awards(&mut self, v: &View) {
        if self.header(v, v.t("awards")) {
            self.go(self.back);
            return;
        }
        v.label(
            64.,
            -210.,
            310.,
            16.,
            v.mint,
            format!(
                "{}   •   ★ {}",
                v.fmt("defeated", &[self.data.pref[10]]),
                self.data.book.values().map(|r| r.0).sum::<usize>()
            ),
        );
        for (i, n) in [
            self.data.pref[1],
            self.data.pref[2],
            self.data.pref[4],
            self.data.top / 10,
        ]
        .into_iter()
        .enumerate()
        {
            let x = -291. + 194. * i as f32;
            v.fill(v.rect(x, -114., 185., 86.), v.tile, 14.);
            v.label(x, -127., 155., 24., v.fg, n);
            v.label(
                x,
                -98.,
                155.,
                14.,
                v.ink,
                v.t(["wins", "perfect", "combo", "chapters"][i]),
            );
        }
        v.label(0., -28., 550., 21., v.fg, v.t("collection"));
        for i in 0..5 {
            let x = -304. + 152. * i as f32;
            let ok = i < self.medals();
            v.fill(v.rect(x, 86., 142., 152.), v.tile, 15.);
            self.sample(v, x, 49., 10 + i, if ok { v.ink } else { v.muted }, 0);
            v.label(
                x,
                89.,
                124.,
                16.,
                if ok { v.mint } else { v.fg },
                v.t(GEMS[i]),
            );
            if v.button(
                x,
                130.,
                120.,
                37.,
                if ok {
                    "✓".to_owned()
                } else {
                    format!("★ {}", MEDALS[i])
                },
                ok,
            ) && ok
            {
                self.data.pref[9] = 10 + i;
                self.persist();
                self.sound(3)
            }
        }
        v.label(
            0.,
            202.,
            580.,
            16.,
            v.muted,
            v.fmt("defeated", &[self.data.pref[10]]),
        );
    }
    fn settings(&mut self, v: &View) {
        let tall = cfg!(target_os = "android") && v.portrait();
        v.panel(616., if tall { 820. } else { 504. });
        v.label(
            0.,
            if tall { -360. } else { -229. },
            420.,
            if tall { 32. } else { 23. },
            v.fg,
            v.t("settings"),
        );
        let mobile = cfg!(target_os = "android");
        let tabs = [
            "general",
            "style",
            "trails",
            "language",
            if mobile { "device" } else { "backup" },
        ];
        let step = 565. / tabs.len() as f32;
        for (i, key) in tabs.iter().enumerate() {
            if v.button(
                if tall {
                    if i < 3 {
                        (i as f32 - 1.) * 190.
                    } else {
                        (i as f32 - 3.5) * 285.
                    }
                } else {
                    (i as f32 - 2.) * step
                },
                if tall {
                    if i < 3 {
                        -283.
                    } else {
                        -204.
                    }
                } else {
                    -181.
                },
                if tall {
                    if i < 3 {
                        180.
                    } else {
                        275.
                    }
                } else {
                    step - 5.
                },
                if tall { 70. } else { 39. },
                v.t(key),
                i == self.tab,
            ) {
                self.tab = i;
                self.sound(3)
            }
        }
        let y = if tall { 326. } else { 198. };
        let h = if tall { 74. } else { 44. };
        if v.button(102., y, 330., h, v.t("updCheck"), false) {
            self.updates.check(&v.ctx, true);
            return;
        }
        if v.esc || v.button(-176., y, 188., h, v.t("back"), false) {
            self.go(Page::Home);
            return;
        }
        match self.tab {
            0 => {
                v.label(-106., -138., 200., 15., v.muted, v.t("theme"));
                let themes = &[
                    ("light", 1),
                    ("dark", 0),
                    ("automatic", crate::mobile::SYSTEM_THEME),
                ][..if mobile { 3 } else { 2 }];
                let width = 420. / themes.len() as f32;
                for (i, &(key, value)) in themes.iter().enumerate() {
                    if v.button(
                        (i as f32 - (themes.len() - 1) as f32 / 2.) * width,
                        -92.,
                        width - 10.,
                        48.,
                        v.t(key),
                        self.data.pref[0] == value,
                    ) {
                        self.data.pref[0] = value;
                        v.ctx.request_repaint();
                        self.persist();
                        self.sound(3)
                    }
                }
                v.fill(v.rect(0., -44., 410., 1.), v.soft, 0.);
                v.label(-90., -14., 230., 16., v.fg, v.t("volume"));
                v.label(
                    169.,
                    -14.,
                    71.,
                    16.,
                    v.mint,
                    format!("{}%", self.data.pref[5]),
                );
                let r = v.rect(0., 36., 398., 42.);
                if v.hot(r) && v.ctx.input(|i| i.pointer.primary_down()) {
                    let n = ((v.mouse.x - r.left()) / r.width() * 100.).round() as usize;
                    if self.data.pref[5] != n {
                        self.data.pref[5] = n;
                        self.persist()
                    }
                }
                if r.contains(v.mouse) && v.ctx.input(|i| i.pointer.primary_released()) {
                    self.sound(3)
                }
                let l = self.data.pref[5] as f32 * 3.98;
                v.fill(v.rect(0., 36., 398., 8.), v.soft, 4.);
                v.fill(v.rect(-199. + l / 2., 36., l, 8.), v.mint, 4.);
                v.p.circle_filled(v.pt(l - 199., 36.), 11. * v.k, v.mint);
                v.label(-103., 100., 204., 16., v.fg, v.t("mute"));
                if v.button(
                    165.,
                    100.,
                    74.,
                    37.,
                    if self.data.pref[6] == 0 { "○" } else { "✓" },
                    self.data.pref[6] != 0,
                ) {
                    self.data.pref[6] ^= 1;
                    self.sound(3);
                    self.persist()
                }
            }
            1 => {
                for i in 0..15 {
                    let x = -189. + 189. * (i % 3) as f32;
                    let y = -123. + 57. * (i / 3) as f32;
                    let r = v.rect(x, y, 182., 49.);
                    let locked = i >= 10 + self.medals();
                    let hot = v.hot(r);
                    let active = i == self.data.pref[9];
                    v.fill(
                        r,
                        if active {
                            v.mint
                        } else if hot {
                            v.muted
                        } else {
                            v.soft
                        },
                        12.,
                    );
                    v.fill(r.shrink(1.5 * v.k), v.tile, 11.);
                    if locked {
                        v.crown(v.pt(x - 32., y), 10. * v.k, v.orange);
                        v.label(x + 23., y, 62., 16., v.ink, MEDALS[i - 10])
                    } else {
                        self.sample(v, x, y, i, v.ink, 0);
                        if active {
                            v.label(x + 68., y, 16., 16., v.mint, "✓")
                        }
                    }
                    if !locked && hot && v.click {
                        self.data.pref[9] = i;
                        self.persist();
                        self.sound(3)
                    }
                }
            }
            2 => self.trails(v),
            3 => {
                for (i, name) in LANG.iter().enumerate() {
                    if v.button(
                        -143. + 286. * (i % 2) as f32,
                        -123. + 57. * (i / 2) as f32,
                        274.,
                        49.,
                        name,
                        v.lang == i,
                    ) {
                        self.data.pref[8] = i;
                        self.persist();
                        self.sound(3)
                    }
                }
            }
            #[cfg(target_os = "android")]
            4 => self.device_settings(v),
            _ => {
                v.label(0., -112., 496., 24., v.fg, &self.data.name);
                v.label(
                    0.,
                    -76.,
                    478.,
                    16.,
                    v.mint,
                    format!(
                        "{}   •   {} {}",
                        v.fmt("level", &[self.data.level]),
                        v.t("wins"),
                        self.data.pref[1]
                    ),
                );
                v.label(0., -41., 529., 14., v.ink, v.t("portable"));
                if v.button(0., 13., 396., 49., v.t("exportSave"), true) {
                    let message = match export(&self.folder, &self.data.encode(), false) {
                        Ok(path) => format!("{} • {}", v.t("savedCopy"), path.display()),
                        Err(e) => format!("{} • {e}", v.t("error")),
                    };
                    self.toast(message);
                }
                if v.button(0., 77., 396., 49., v.t("importSave"), false) {
                    self.import(v)
                }
            }
        }
    }
    fn import(&mut self, v: &View) {
        #[cfg(windows)]
        let path = rfd::FileDialog::new()
            .set_title(v.t("importSave"))
            .add_filter("ViraFlecha", &["vfsave"])
            .set_directory(&self.folder)
            .pick_file();
        #[cfg(not(windows))]
        let path = std::fs::read_dir(&self.folder).ok().and_then(|items| {
            items
                .flatten()
                .filter(|e| e.path().extension().is_some_and(|x| x == "vfsave"))
                .max_by_key(|e| e.metadata().and_then(|m| m.modified()).ok())
                .map(|e| e.path())
        });
        if let Some(f) = path {
            self.incoming = std::fs::metadata(&f)
                .ok()
                .filter(|m| m.len() <= 1048576)
                .and_then(|_| std::fs::read(f).ok())
                .and_then(|d| unpack(&d));
            if self.incoming.is_some() {
                self.name_parent = self.page;
                self.go(Page::Import)
            } else {
                self.toast(v.t("badBackup").into())
            }
        }
    }
    fn confirm_import(&mut self, v: &View) {
        v.panel(548., 276.);
        let p = self.incoming.as_ref().unwrap();
        v.label(0., -93., 488., 24., v.fg, v.t("importSave"));
        v.label(
            0.,
            -46.,
            485.,
            18.,
            v.mint,
            format!("{}  •  {}", p.name, v.fmt("level", &[p.level])),
        );
        let existing = !self.data.name.is_empty()
            || self.data.level != 1
            || self.data.runs.iter().any(Option::is_some)
            || self.data.pref[1] != 0;
        if existing {
            v.label(0., 3., 504., 15., v.ink, v.t("replaceSave"))
        }
        if v.button(-122., 78., 219., 48., v.t("back"), false) || v.esc {
            self.incoming = None;
            self.go(self.name_parent)
        } else if v.button(122., 78., 219., 48., v.t("importSave"), true) {
            if existing && export(&self.folder, &self.data.encode(), true).is_err() {
                self.toast(v.t("error").into());
                return;
            }
            self.data = self.incoming.take().unwrap();
            self.preview = Board::load(0, self.data.level, tier(self.data.level));
            self.persist();
            self.go(Page::Home)
        }
    }
}
