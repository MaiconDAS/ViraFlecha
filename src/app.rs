use crate::{audio::Audio, engine::*, render::*, save::*, view::*};
use eframe::egui::*;
use std::{
    path::PathBuf,
    time::{Duration, Instant},
};
const HOLD_SECONDS: f64 = 0.23;
const PAN_SLOP: f32 = 12.;
// The mouse often starts travelling to the next target before button-up.
// Keep the down target, but reject deliberate drags and never retarget on release.
fn within_tap(compact: bool, elapsed: f64, distance: f32) -> bool {
    let radius = if compact {
        PAN_SLOP
    } else if elapsed < 0.16 {
        96.
    } else {
        16.
    };
    distance <= radius
}
#[derive(Copy, Clone, PartialEq)]
pub enum Page {
    Extras,
    Home,
    #[cfg(target_os = "android")]
    Theme,
    Name,
    Free,
    Map,
    Profile,
    Awards,
    Settings,
    Resume,
    Play,
    Confirm,
    Import,
}
pub struct App {
    pub flag_at: f64,
    pub shield_at: f64,
    pub changed: f64,
    pub updates: crate::updates::Updates,
    pub streak: crate::streak::Streak,
    pub(crate) viewport_size: Vec2,
    pub(crate) pan_start: Option<(Pos2, Pos2)>,
    pub(crate) pinching: bool,
    camera_dirty: bool,
    #[cfg(target_os = "android")]
    pub device: crate::device::Device,
    #[cfg(target_os = "android")]
    pub mobile: Option<android_activity::AndroidApp>,
    pub data: Profile,
    pub store: Store,
    pub folder: PathBuf,
    pub game: Game,
    pub page: Page,
    pub back: Page,
    pub tab: usize,
    pub chosen: usize,
    pub editing: String,
    pub focus: bool,
    pub notice: String,
    pub until: f64,
    pub incoming: Option<Profile>,
    pub recent: [usize; 4],
    pub audio: Audio,
    pub since: Instant,
    pub last: f64,
    pub active: bool,
    pub press: Option<(usize, f64, Pos2)>,
    pub dragging: bool,
    pub earned: bool,
    pub new_trail: Option<usize>,
    pub record: bool,
    pub preview: Board,
    pub delayed: Vec<(f64, usize)>,
    pub request: (usize, usize),
    pub name_parent: Page,
}
impl App {
    pub fn new(
        cc: &eframe::CreationContext<'_>,
        root: PathBuf,
        folder: PathBuf,
    ) -> Result<Self, std::io::Error> {
        fonts(&cc.egui_ctx);
        let updates = crate::updates::Updates::new(&root);
        let (store, data) = Store::open(root)?;
        let level = data.level;
        let p = if data.name.is_empty() {
            #[cfg(target_os = "android")]
            {
                Page::Theme
            }
            #[cfg(not(target_os = "android"))]
            {
                Page::Name
            }
        } else {
            Page::Home
        };
        Ok(Self {
            flag_at: -5.,
            shield_at: -5.,
            changed: 0.,
            updates,
            streak: Default::default(),
            viewport_size: Vec2::ZERO,
            pan_start: None,
            pinching: false,
            camera_dirty: false,
            #[cfg(target_os = "android")]
            mobile: None,
            #[cfg(target_os = "android")]
            device: Default::default(),
            page: p,
            back: Page::Home,
            name_parent: p,
            chosen: level,
            tab: 0,
            notice: String::new(),
            until: 0.,
            focus: true,
            editing: data.name.clone(),
            incoming: None,
            recent: [0; 4],
            audio: Audio::new(),
            since: Instant::now(),
            last: 0.,
            active: true,
            press: None,
            dragging: false,
            earned: false,
            new_trail: None,
            record: false,
            delayed: vec![],
            request: (0, level),
            game: Game::new(0, level, tier(level), None, 0.),
            preview: Board::load(0, level, tier(level)),
            store,
            data,
            folder,
        })
    }
    pub fn persist(&self) {
        self.store.push(&self.data)
    }
    pub fn sound(&self, id: usize) {
        self.audio.send(
            id,
            if self.data.pref[6] == 0 {
                self.data.pref[5] as f32
                    * 0.0001
                    * self.data.plus.volumes[match id {
                        0 => 0,
                        2 => 1,
                        _ => 2,
                    }] as f32
            } else {
                0.
            },
        )
    }
    pub fn go(&mut self, page: Page) {
        self.press = None;
        self.pan_start = None;
        self.pinching = false;
        self.dragging = false;
        self.changed = self.last;
        self.page = page;
        self.sound(3)
    }
    pub fn toast(&mut self, s: String) {
        self.notice = s;
        self.until = self.since.elapsed().as_secs_f64() + 4.
    }
    pub fn available(&self) -> usize {
        tier(self.data.level.max(self.data.top + 1))
    }
    pub fn medals(&self) -> usize {
        MEDALS.partition_point(|m| *m <= self.data.pref[10])
    }
    pub fn saved(&self, slot: usize, id: usize, half: bool) -> Option<&Snap> {
        self.data.runs[slot * 2 + half as usize]
            .as_ref()
            .filter(|x| x.id == id)
    }
    pub fn request(&mut self, slot: usize, id: usize) {
        self.back = self.page;
        self.request = (slot, id);
        if self.saved(slot, id, false).is_some() || self.saved(slot, id, true).is_some() {
            self.go(Page::Resume)
        } else {
            self.start(slot, id, 2)
        }
    }
    pub fn random(&mut self, m: usize) {
        let old = self.data.runs[m * 2]
            .as_ref()
            .or(self.data.runs[m * 2 + 1].as_ref())
            .map_or(self.recent[m], |s| s.id);
        let mut id = rand::random::<usize>() % 1500 + 1;
        while id == old {
            id = rand::random::<usize>() % 1500 + 1
        }
        self.start(m, id, 2)
    }
    pub fn start(&mut self, slot: usize, id: usize, action: usize) {
        let t = if slot >= DAILY {
            0
        } else if mode(slot) == 0 {
            tier(id)
        } else {
            self.available()
        };
        let saved = match action {
            0 => self.saved(slot, id, false).cloned(),
            1 => self.saved(slot, id, true).cloned(),
            _ => {
                self.data.runs[slot * 2] = None;
                self.data.runs[slot * 2 + 1] = None;
                None
            }
        };
        if slot > 0 && slot < 4 {
            self.recent[slot] = id
        }
        self.press = None;
        self.pan_start = None;
        self.pinching = false;
        self.dragging = false;
        self.record = false;
        self.earned = false;
        self.last = self.since.elapsed().as_secs_f64();
        self.streak = Default::default();
        self.flag_at = -5.;
        self.shield_at = -5.;
        self.game = Game::new(slot, id, t, saved, self.last);
        self.data.plus.start(slot, id, action);
        if self.data.plus.reduced {
            self.game.intro = 0.;
        }
        self.page = Page::Play;
        if self.game.intro > 0. && self.game.lesson == 0 {
            self.sound(8)
        }
        if self.game.lesson == 0 {
            self.snapshot()
        }
        self.persist()
    }
    fn snapshot(&mut self) {
        let g = &self.game;
        if g.end.is_none() && g.lesson == 0 {
            self.data.runs[2 * g.slot] = Some(g.s.clone())
        }
    }
    pub(crate) fn leave(&mut self) {
        self.snapshot();
        self.persist();
        self.preview = Board::load(0, self.data.level, tier(self.data.level));
        if self.game.slot >= DAILY {
            self.tab = 0;
            self.go(Page::Extras)
        } else if self.game.slot == 4 {
            self.chosen = self.game.s.id;
            self.go(Page::Map)
        } else {
            self.go(Page::Home)
        }
    }
    fn fire(&mut self, i: usize, now: f64) {
        let shield = self.game.s.shield;
        let Some(e) = self.game.play(i, now) else {
            return;
        };
        if self.game.s.shield < shield {
            self.shield_at = now;
        }
        self.streak.tap(now, !e.collision);
        #[cfg(target_os = "android")]
        if !self.device.silent {
            if let Some(a) = &self.mobile {
                crate::device::action(
                    a,
                    if e.collision {
                        4
                    } else if e.power {
                        5
                    } else {
                        3
                    },
                );
            }
        }
        let slot = self.game.slot;
        let s = &self.game.s;
        if e.collision {
            let delay = now + self.game.anim[i].approach();
            self.delayed.push((delay, 1));
            if e.lost {
                self.delayed.push((delay, 6));
            }
        } else {
            self.sound(if e.power { 2 } else { 0 })
        }
        let old = self.medals();
        if self.game.left == 0 && mode(slot) == 0 {
            self.record =
                self.data.book.get(&s.id).is_none_or(|x| {
                    x.2 > s.elapsed || x.1 > s.turns || x.0 < self.data.plus.stars(&self.game)
                }) || self.data.plus.records.get(&s.id).is_some_and(|r| {
                    r[1] > s.errors + 1 || r[2] < self.data.plus.runs[slot][1] + 1
                });
        }
        let before = crate::trails::available(self.data.top);
        self.data.record(&self.game, &e);
        self.new_trail = (crate::trails::available(self.data.top) > before).then_some(before);
        self.earned = self.medals() > old;
        if self.game.end.is_some() {
            self.data.runs[2 * slot] = None;
            if self.game.left == 0 || self.game.exhausted() {
                self.data.runs[2 * slot + 1] = None
            }
            self.sound(if self.game.left == 0 { 5 } else { 7 })
        } else {
            if self.game.left * 2 <= s.cells.len()
                && s.picks == 0
                && self.data.runs[2 * slot + 1].is_none()
            {
                let mut h = s.clone();
                h.lives = 6;
                h.zoom = 1.;
                h.pan = [0.; 2];
                self.flag_at = now;
                self.data.runs[2 * slot + 1] = Some(h);
                self.sound(4);
            }
            self.snapshot()
        }
        self.persist()
    }
    fn controls(&mut self, v: &View) {
        let ctx = &v.ctx;
        if v.esc {
            self.go(Page::Confirm);
            return;
        }
        let mut changed = false;
        ctx.input(|input| {
            if input.key_pressed(Key::G) {
                self.data.pref[7] ^= 1;
                changed = true
            }
            if input.key_pressed(Key::Num0) {
                self.game.s.zoom = 1.;
                self.game.s.pan = [0.; 2];
                changed = true
            }
            if input.events.iter().any(|e| {
                matches!(
                    e,
                    eframe::egui::Event::Touch {
                        phase: TouchPhase::Cancel,
                        ..
                    }
                )
            }) {
                self.press = None;
                self.pan_start = None;
                self.pinching = false;
                return;
            }
            if let Some(mt) = input.multi_touch() {
                self.pan_start = None;
                self.pinching = true;
                self.press = None;
                let cam = Camera::new(v, &self.game);
                cam.adjust(
                    &mut self.game,
                    mt.center_pos,
                    mt.translation_delta,
                    mt.zoom_delta,
                );
                changed = true;
                return;
            }
            if self.pinching {
                self.press = None;
                self.pan_start = None;
                self.pinching = input.pointer.primary_down();
                return;
            }
            let mut at = v.mouse;
            for event in &input.events {
                let cam = Camera::new(v, &self.game);
                match event {
                    eframe::egui::Event::PointerMoved(p) => {
                        at = *p;
                        if let Some((start, last)) = self.pan_start {
                            if p.distance(start) > PAN_SLOP || last != start {
                                self.press = None;
                                cam.adjust(&mut self.game, *p, *p - last, 1.);
                                self.pan_start = Some((start, *p));
                                changed = true;
                            }
                        }
                        if let Some((_, since, origin)) = self.press {
                            if !within_tap(v.compact(), v.now - since, p.distance(origin)) {
                                self.press = None
                            }
                        }
                    }
                    eframe::egui::Event::MouseWheel { delta, .. } if cam.bounds.contains(at) => {
                        let factor = 1.18f32.powf((delta.y / 50.).clamp(-3., 3.));
                        cam.adjust(&mut self.game, at, Vec2::ZERO, factor);
                        changed = true;
                    }
                    eframe::egui::Event::PointerButton {
                        pos,
                        button: PointerButton::Primary,
                        pressed,
                        ..
                    } => {
                        if *pressed {
                            self.pan_start = if v.compact() && cam.bounds.contains(*pos) {
                                Some((*pos, *pos))
                            } else {
                                None
                            };
                            self.press = cam.hit(&self.game, *pos).map(|i| (i, v.now, *pos))
                        } else {
                            self.pan_start = None;
                            if let Some((i, time, start)) = self.press.take() {
                                if v.now - time < HOLD_SECONDS
                                    && within_tap(v.compact(), v.now - time, pos.distance(start))
                                    && cam.bounds.contains(*pos)
                                {
                                    self.fire(i, v.now)
                                }
                            }
                        }
                    }
                    _ => {}
                }
            }
            if input.pointer.button_pressed(PointerButton::Middle) {
                self.dragging = Camera::new(v, &self.game).bounds.contains(at);
                self.press = None
            }
            if self.dragging {
                if input.pointer.middle_down() {
                    let cam = Camera::new(v, &self.game);
                    cam.adjust(&mut self.game, at, input.pointer.delta(), 1.);
                    changed = true
                } else {
                    self.dragging = false
                }
            }
        });
        self.camera_dirty |= changed;
        if self.camera_dirty && !self.pinching && !self.dragging && self.pan_start.is_none() {
            self.camera_dirty = false;
            self.snapshot();
            self.persist()
        }
    }
    fn gameplay(&mut self, v: &View) {
        let live = self.page == Page::Play
            && self.game.end.is_none()
            && self.game.lesson == 0
            && v.now >= self.game.start + self.game.intro;
        if live {
            self.controls(v)
        }
        let g = &self.game;
        let cam = Camera::new(v, g);
        let hover = if live && !self.dragging {
            cam.hit(g, v.mouse)
        } else {
            None
        };
        if hover.is_some() {
            v.ctx.set_cursor_icon(CursorIcon::PointingHand)
        }
        if self.dragging {
            v.ctx.set_cursor_icon(CursorIcon::Grabbing)
        }
        let guide = self
            .press
            .filter(|(_, t, _)| v.now - *t >= HOLD_SECONDS && g.s.picks == 0)
            .map(|x| x.0);
        if let Some((_, time, _)) = self.press {
            let wait = time + HOLD_SECONDS - v.now;
            if wait > 0. {
                v.ctx.request_repaint_after(Duration::from_secs_f64(wait))
            }
        }
        let preview = hover.map_or_else(Vec::new, |i| g.b.targets(&g.s, i));
        paint(
            v,
            g,
            &cam,
            self.data.pref[9],
            self.data.pref[11],
            self.data.pref[7] == 1,
            hover,
            guide,
            &preview,
        );
        let (quit, grid, reset) = self.hud(v, hover, guide, preview.len());
        if live && reset && !self.pinching {
            if cfg!(target_os = "android")
                && (self.game.s.zoom - 1.).abs() < 0.01
                && self.game.s.pan == [0.; 2]
            {
                let factor = (25. * v.touch_scale() / cam.cell).clamp(1.5, 5.);
                cam.adjust(&mut self.game, cam.bounds.center(), Vec2::ZERO, factor);
            } else {
                self.game.s.pan = [0.; 2];
                self.game.s.zoom = 1.;
            }
            self.snapshot();
            self.persist();
            v.ctx.request_repaint();
        }
        if live && grid {
            self.data.pref[7] ^= 1;
            self.sound(3);
            self.persist()
        }
        if live && quit {
            self.go(Page::Confirm);
            return;
        }
        if self.page == Page::Confirm {
            v.panel(514., 238.);
            v.label(0., -65., 452., 24., v.fg, v.t("quitTitle"));
            v.label(0., -13., 460., 16., v.ink, v.t("auto"));
            if v.button(-117., 59., 212., 48., v.t("exit"), false) {
                self.leave()
            } else if (!live && v.esc) || v.button(117., 59., 212., 48., v.t("keepPlaying"), true) {
                self.go(Page::Play)
            }
            return;
        }
        let g = &self.game;
        let s = &g.s;
        if g.lesson != 0 {
            let id = g.lesson;
            v.panel(558., 320.);
            v.label(
                0.,
                -124.,
                490.,
                15.,
                v.muted,
                format!("{}   /   {}", v.fmt("level", &[s.id]), v.t("newSkill")),
            );
            self.sample(v, 0., -63., self.data.pref[9], v.power(id), id);
            v.label(0., 1., 495., 26., v.power(id), v.t(&format!("name{id}")));
            v.label(0., 40., 502., 17., v.fg, v.t(&format!("skill{id}")));
            if v.button(0., 101., 280., 48., v.t("understood"), true) || v.enter {
                self.game.lesson = 0;
                self.game.start = v.now;
                self.sound(8);
                self.snapshot();
                self.persist()
            }
        } else if v.now < g.start + g.intro {
            v.fill(v.area, v.bg.gamma_multiply(0.91), 0.);
            if !v.reduced {
                let age = (v.now - g.start) as f32;
                for i in 0..(8 + s.id / 10 % 12) {
                    let axis = Vec2::angled(
                        i as f32 * std::f32::consts::TAU / (8 + s.id / 10 % 12) as f32 + age * 0.65,
                    );
                    let p = v.pt(0., -72.);
                    v.p.line_segment(
                        [
                            p + axis * 38. * v.k,
                            p + axis * (46. + 4. * (age * 7.).sin()) * v.k,
                        ],
                        Stroke::new(1.8 * v.k, v.orange),
                    );
                }
                v.ctx.request_repaint();
            }
            v.crown(v.pt(0., -72.), 26. * v.k, v.orange);
            v.label(0., -24., 400., 17., v.muted, v.fmt("chapter", &[s.id / 10]));
            v.label(0., 23., 570., 39., v.orange, boss_name(v, s.id));
            v.label(
                0.,
                75.,
                550.,
                17.,
                v.ink,
                v.fmt(
                    "summary",
                    &[
                        s.cells.len(),
                        g.b.pieces.iter().filter(|a| a.power > 0).count(),
                    ],
                ),
            );
            v.ctx.request_repaint()
        } else if let Some(end) = g.end {
            self.result(v, v.now - end)
        }
    }
    fn result(&mut self, v: &View, age: f64) {
        let g = &self.game;
        let s = &g.s;
        let id = s.id;
        let slot = g.slot;
        if !v.reduced && age < 0.55 {
            v.ctx.request_repaint();
            return;
        }
        if g.left > 0 {
            let can = !g.exhausted() && self.saved(slot, id, true).is_some();
            v.panel(526., 244.);
            v.label(
                0.,
                -66.,
                490.,
                25.,
                v.red,
                v.t(if g.exhausted() { "out" } else { "empty" }),
            );
            v.label(
                0.,
                -12.,
                460.,
                17.,
                v.ink,
                v.t(if can { "resume" } else { "retry" }),
            );
            if can {
                if v.button(-116., 62., 218., 48., v.t("restart"), false) {
                    self.start(slot, id, 2)
                } else if v.button(116., 62., 218., 48., v.t("restore"), true) {
                    self.start(slot, id, 1)
                }
            } else if age > 2.65 {
                self.start(slot, id, 2)
            } else {
                v.ctx.request_repaint_after(Duration::from_millis(80))
            }
            return;
        }
        if !v.reduced && age < 3.3 {
            for i in 0..v.quality.particles(if g.boss() { 140 } else { 85 }) {
                let y = ((age - 0.55) as f32 * (0.53 + (i % 7) as f32 * 0.04)
                    - (i % 13) as f32 / 16.)
                    * v.area.height();
                let x = v.area.width() * ((i * 37) % 89) as f32 / 89.
                    + 12. * (age as f32 * 3. + i as f32).sin();
                v.fill(
                    Rect::from_center_size(pos2(x, y), vec2(6., 9.) * v.k),
                    [v.orange, v.mint, v.ink][i % 3],
                    1.,
                );
            }
            v.ctx.request_repaint()
        }
        v.panel(566., 356.);
        v.label(
            0.,
            -128.,
            528.,
            26.,
            v.fg,
            if mode(slot) != 0 {
                v.t("clear").into()
            } else if id == 2000 {
                v.t("finished").into()
            } else if g.boss() {
                v.fmt("chapterDone", &[id / 10])
            } else {
                v.fmt("complete", &[id])
            },
        );
        for j in 0..3 {
            v.label(
                (j as f32 - 1.) * 45.,
                -79.,
                42.,
                35.,
                if j < self.data.plus.stars(g) {
                    v.orange
                } else {
                    v.soft
                },
                "★",
            )
        }
        v.label(
            0.,
            -29.,
            518.,
            17.,
            v.ink,
            v.fmt("score", &[s.turns, s.errors, s.combo]),
        );
        v.label(
            0.,
            13.,
            458.,
            19.,
            v.mint,
            format!(
                "{}  {}",
                clock(s.elapsed),
                if self.record { v.t("record") } else { "" }
            ),
        );
        v.label(
            0.,
            58.,
            500.,
            16.,
            v.muted,
            if let Some(i) = self.new_trail {
                format!("{}  ·  {}", v.t("trailWon"), v.t(crate::trails::NAMES[i]))
            } else if self.earned {
                v.fmt("earned", &[10 + self.medals()])
            } else if slot == 4 {
                format!(
                    "{}   ·   {}",
                    v.fmt("chapter", &[id.div_ceil(10)]),
                    self.chapter_label(v, id)
                )
            } else if slot == DAILY {
                format!("{}   {}", v.t("record"), clock(self.data.plus.daily_time))
            } else if slot == ZEN {
                format!("Zen   ·   {}", self.data.plus.zen_wins)
            } else if slot > 0 {
                v.t("again").to_owned()
            } else if id == 2000 {
                v.t("cycle").into()
            } else {
                v.fmt("unlock", &[id + 1])
            },
        );
        let campaign = mode(slot) == 0;
        if campaign && v.button(0., 122., 202., 49., v.t("replay"), false) {
            self.start(4, id, 2);
            return;
        }
        let (offset, width) = if campaign { (184., 148.) } else { (121., 223.) };
        if v.button(-offset, 122., width, 49., v.t("exit"), false) || v.esc {
            self.leave();
            self.page = Page::Home
        } else if v.button(
            offset,
            122.,
            width,
            49.,
            v.t(if slot == DAILY {
                "replay"
            } else if slot == 4 {
                "stages"
            } else if slot == 0 {
                "next"
            } else {
                "draw"
            }),
            true,
        ) || v.enter
        {
            if slot == 4 {
                self.leave()
            } else if slot > 0 {
                if slot == DAILY {
                    self.daily()
                } else if slot == ZEN {
                    self.start(ZEN, rand::random::<usize>() % 1500 + 1, 2)
                } else {
                    self.random(slot)
                }
            } else {
                self.start(0, self.data.level, 2)
            }
        }
    }
}
pub fn boss_name(v: &View, id: usize) -> String {
    format!(
        "{} · {}{}",
        v.t(if id == 2000 {
            "boss4"
        } else if id % 1000 == 0 {
            "boss3"
        } else if id % 100 == 0 {
            "boss2"
        } else if id % 50 == 0 {
            "boss1"
        } else {
            "boss0"
        }),
        [
            "Al", "Bel", "Cor", "Da", "El", "Fen", "Ga", "Hel", "Io", "Jun", "Kai", "Lum", "Mir",
            "Nor", "Ori", "Pra", "Sol", "Tal", "Ur", "Val"
        ][(id / 10 - 1) / 10],
        ["ris", "ven", "dor", "na", "xis", "thar", "iel", "mos", "ora", "ion"][(id / 10 - 1) % 10]
    )
}
impl eframe::App for App {
    fn update(&mut self, ctx: &Context, _: &mut eframe::Frame) {
        #[cfg(target_os = "android")]
        if let Some(app) = &self.mobile {
            let typing = ctx.wants_keyboard_input();
            if self.active
                && typing
                    != ctx.data_mut(|d| {
                        let key = Id::new("keyboard");
                        let old = d.get_temp::<bool>(key).unwrap_or(false);
                        d.insert_temp(key, typing);
                        old
                    })
            {
                if typing {
                    app.show_soft_input(false)
                } else {
                    app.hide_soft_input(false)
                }
            }
        }
        let now = self.since.elapsed().as_secs_f64();
        let focused = ctx.input(|i| i.focused);
        if self.page == Page::Play
            && self.active
            && self.game.end.is_none()
            && self.game.lesson == 0
        {
            let dt = (now - self.last.max(self.game.start + self.game.intro)).clamp(0., 5.);
            self.game.s.elapsed += dt;
            if self.game.slot < DAILY {
                self.data.stats.time += dt;
                let day_now = today();
                self.data.days.entry(day_now).or_default().time += dt;
                self.data
                    .days
                    .retain(|day, _| *day <= day_now && day + 28 > day_now);
            }
            if !focused {
                self.press = None;
                self.dragging = false;
                self.snapshot();
                self.persist()
            }
        }
        #[cfg(target_os = "android")]
        if focused != self.active {
            if !focused {
                self.pan_start = None;
                self.pinching = false;
                self.streak = Default::default();
                self.delayed.clear();
            }
            self.audio.focus(focused);
        }
        self.active = focused;
        self.last = now;
        while !self.delayed.is_empty() && self.delayed[0].0 <= now {
            let (_, id) = self.delayed.remove(0);
            self.sound(id)
        }
        if let Some(next) = self.delayed.first() {
            ctx.request_repaint_after(Duration::from_secs_f64((next.0 - now).max(0.)));
        }
        if focused && self.page == Page::Play && self.game.end.is_none() && self.game.lesson == 0 {
            ctx.request_repaint_after(Duration::from_secs(4));
        } else if focused && self.page == Page::Extras && self.tab == 0 {
            ctx.request_repaint_after(Duration::from_secs(30));
        }
        if focused && now < self.until {
            ctx.request_repaint_after(Duration::from_secs_f64(self.until - now));
        }
        CentralPanel::default().frame(Frame::NONE).show(ctx, |ui| {
            #[cfg(not(target_os = "android"))]
            let light = self.data.pref[0] != 0;
            #[cfg(target_os = "android")]
            let light = crate::mobile::theme_light(self.data.pref[0], || {
                self.mobile.as_ref().is_some_and(|app| {
                    matches!(
                        app.config().ui_mode_night(),
                        ndk::configuration::UiModeNight::Yes
                    )
                })
            });
            let mut v = View::new(ui, self.data.pref[8], light, now);
            #[cfg(target_os = "android")]
            if let Some(app) = &self.mobile {
                v.quality = self.device.quality;
                let r = app.content_rect();
                let p = ctx.pixels_per_point();
                let safe = v.area.intersect(Rect::from_min_max(
                    pos2(r.left as f32, r.top as f32) / p,
                    pos2(r.right as f32, r.bottom as f32) / p,
                ));
                if safe.width() > 160. && safe.height() > 160. {
                    v.area = safe;
                }
            }
            #[cfg(target_os = "android")]
            self.device_back(&mut v);
            if v.area.width() < 40. || v.area.height() < 40. {
                return;
            }
            if self.viewport_size != v.area.size() {
                self.press = None;
                self.pan_start = None;
                self.dragging = false;
                self.pinching = false;
                self.viewport_size = v.area.size();
                v.click = false;
            }
            if v.compact() {
                let (w, h) = match self.page {
                    Page::Home if v.portrait() => (374., 580.),
                    Page::Map if v.portrait() => (378., 616.),
                    Page::Home => (760., 486.),
                    #[cfg(target_os = "android")]
                    Page::Theme => (364., 420.),
                    Page::Name => (506., 392.),
                    Page::Free => (520., 474.),
                    Page::Settings if cfg!(target_os = "android") && v.portrait() => (634., 846.),
                    Page::Settings => (634., 525.),
                    Page::Play | Page::Confirm => (588., 396.),
                    Page::Resume | Page::Import => (590., 465.),
                    _ => (860., 530.),
                };
                v.k = (v.area.width() / w).min(v.area.height() / h).min(1.65);
            }
            if self.page == Page::Extras {
                v.k = (v.area.width() / 390.).min(v.area.height() / 580.).min(1.5);
            }
            self.decorate(&mut v);
            v.fill(v.area, v.bg, 0.);
            if matches!(self.page, Page::Home | Page::Settings) {
                if self.updates.poll(&v.ctx, self.page == Page::Home) {
                    #[cfg(target_os = "android")]
                    if let Some(a) = &self.mobile {
                        crate::device::action(a, 6);
                    }
                    return;
                }
                if self.updates.visible() {
                    self.updates.dialog(&mut v);
                    return;
                }
            }
            if matches!(self.page, Page::Play | Page::Confirm) {
                self.gameplay(&v)
            } else {
                self.menu(ui, &v);
                if !v.reduced {
                    let a = (self.changed + 0.18 - now) / 0.18;
                    if a > 0. {
                        v.fill(v.area, v.bg.gamma_multiply(a.min(1.) as f32), 0.);
                        ctx.request_repaint();
                    }
                    if now < 0.6 && self.page == Page::Home && !v.click {
                        let t = (now / 0.6) as f32;
                        v.fill(v.area, v.bg.gamma_multiply((2. - 2. * t).min(1.)), 0.);
                        v.mark(v.area.center(), 36. * v.k * (1. - t * t));
                        ctx.request_repaint();
                    }
                }
            }
            if self.store.failed.load(std::sync::atomic::Ordering::Relaxed) || v.now < self.until {
                let err = self.store.failed.load(std::sync::atomic::Ordering::Relaxed);
                let s = if err { v.t("error") } else { &self.notice };
                let at = pos2(v.area.center().x, v.area.bottom() - 28. * v.k);
                v.fill(
                    Rect::from_center_size(at, vec2(570., 39.) * v.k),
                    v.tile,
                    12.,
                );
                v.text(
                    at,
                    540. * v.k,
                    14. * v.k,
                    if err { v.red } else { v.mint },
                    s,
                );
            }
        });
        // Process input and audio before pacing presentation. Native relies on vsync.
        #[cfg(target_os = "android")]
        if focused && !ctx.will_discard() {
            let wait = self.device.pacer.delay(self.device.quality, Instant::now());
            if !wait.is_zero() {
                std::thread::sleep(wait);
            }
        }
    }
    fn on_exit(&mut self) {
        if matches!(self.page, Page::Play | Page::Confirm) {
            self.snapshot();
            self.persist()
        }
    }
}
#[test]
fn rapid_mouse_sequence_preserves_down_targets() {
    let mut g = Game::new(0, 1, 0, None, 0.);
    let n = g.left;
    for (i, drift) in [0., 27., 52.].into_iter().enumerate() {
        assert!(within_tap(false, 0.062, drift));
        assert!(!g.play(i, 1.).unwrap().collision);
    }
    assert_eq!(g.left, n - 3);
    assert_eq!(g.s.turns, 3);
    assert!(!within_tap(true, 0.06, 27.));
    assert!(!within_tap(false, 0.18, 52.));
    assert!(!within_tap(false, 0.07, 150.));
}
