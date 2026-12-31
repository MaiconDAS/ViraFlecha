//! Deterministic board decoder, moves and collision rules. No dependency on rendering.
use std::sync::LazyLock;
pub const UNLOCK: [usize; 6] = [10, 20, 50, 500, 900, 1400];
pub const ORDER: [u8; 6] = [1, 3, 2, 4, 6, 5];
pub const MEDALS: [usize; 5] = [2, 10, 20, 100, 200];
pub fn tier(id: usize) -> usize {
    UNLOCK.partition_point(|v| *v <= id)
}
pub const DAILY: usize = 5;
pub const ZEN: usize = 6;
pub fn daily_id(day: usize) -> usize {
    (day % 1500 * 997 + 271) % 1500 + 1
}
pub fn mode(slot: usize) -> usize {
    match slot {
        4 => 0,
        DAILY => 2,
        ZEN => 1,
        _ => slot,
    }
}
pub fn stage_index(m: usize, id: usize) -> usize {
    if m == 0 {
        id - 1
    } else {
        2000 + (m - 1) * 1500 + id - 1
    }
}
pub fn goal(m: usize, id: usize, t: usize) -> usize {
    if t == 0 {
        return 0;
    }
    let i = stage_index(m, id);
    if m == 0 {
        let raw = include_bytes!("../assets/Limits.bin");
        return raw[i] as usize + raw[33500 + i] as usize * 256;
    }
    include_bytes!("../assets/Limits.bin")[2000 + (i - 2000) * 7 + t] as usize
}
pub static METRICS: LazyLock<Vec<[usize; 9]>> = LazyLock::new(|| {
    include_str!("../assets/Strategy.csv")
        .lines()
        .skip(1)
        .map(|line| {
            let mut it = line.split(';');
            std::array::from_fn(|_| it.next().unwrap().parse().unwrap())
        })
        .collect()
});
#[derive(Clone, Default, Debug)]
pub struct Snap {
    pub id: usize,
    pub turns: usize,
    pub lives: usize,
    pub errors: usize,
    pub combo: usize,
    pub elapsed: f64,
    pub zoom: f32,
    pub pan: [f32; 2],
    pub credit: usize,
    pub boost: bool,
    pub tier: usize,
    pub picks: usize,
    pub shield: usize,
    pub cells: Vec<u8>,
}
impl Snap {
    pub fn left(&self) -> usize {
        self.cells.iter().filter(|c| **c != 1).count()
    }
    pub fn budget(&self, m: usize) -> usize {
        (self.cells.len() + self.credit).saturating_sub(self.turns + goal(m, self.id, self.tier))
    }
}
pub struct Piece {
    pub path: Vec<i32>,
    pub bounds: [i32; 4],
    pub corners: Vec<i32>,
    pub d: i32,
    pub power: u8,
    pub blockers: Vec<(usize, usize)>,
}
pub struct Board {
    pub w: i32,
    pub h: i32,
    pub grid: Vec<usize>,
    pub pieces: Vec<Piece>,
    pub bends: usize,
    pub longest: usize,
    pub exits: usize,
}
fn step(j: i32, d: i32, w: i32, h: i32) -> Option<i32> {
    if d == 1 && j % w == w - 1 || d == -1 && j % w == 0 {
        return None;
    }
    (0..w * h).contains(&(j + d)).then_some(j + d)
}
impl Board {
    pub fn load(m: usize, id: usize, t: usize) -> Self {
        let bytes: &[u8] = if m == 0 {
            include_bytes!("../assets/Fases.bin")
        } else {
            include_bytes!("../assets/Livre.bin")
        };
        let idx = id - 1 + m.saturating_sub(1) * 1500;
        let offset =
            |i: usize| u32::from_le_bytes(bytes[i * 4..i * 4 + 4].try_into().unwrap()) as usize;
        let data = &bytes[offset(idx)..offset(idx + 1)];
        Self::decode(data, t)
    }
    pub fn decode(data: &[u8], t: usize) -> Self {
        let (w, h) = (data[0] as i32, data[1] as i32);
        let mut grid = vec![usize::MAX; (w * h) as usize];
        let mut pieces = Vec::new();
        let mut pos = 3;
        let (mut bends, mut longest, mut exits) = (0, 0, 0);
        while pos < data.len() {
            let mut j = u16::from_le_bytes([data[pos], data[pos + 1]]) as i32;
            let flags = data[pos + 2];
            pos += 3;
            let mut path = Vec::with_capacity((flags & 127) as usize);
            let mut bits = 0;
            for k in 0..(flags & 127) as usize {
                if k > 0 {
                    if k % 4 == 1 {
                        bits = data[pos];
                        pos += 1
                    }
                    j = step(j, [1, -1, w, -w][(bits & 3) as usize], w, h).unwrap();
                    bits >>= 2;
                }
                assert_eq!(grid[j as usize], usize::MAX);
                grid[j as usize] = pieces.len();
                path.push(j);
                if k >= 2 && j - path[k - 1] != path[k - 1] - path[k - 2] {
                    bends += 1
                }
            }
            longest = longest.max(path.len());
            let mut bounds = [w, h, 0, 0];
            let mut corners = Vec::new();
            for (i, &cell) in path.iter().enumerate() {
                let (x, y) = (cell % w, cell / w);
                bounds[0] = bounds[0].min(x);
                bounds[1] = bounds[1].min(y);
                bounds[2] = bounds[2].max(x);
                bounds[3] = bounds[3].max(y);
                if i == 0 || i + 1 == path.len() || cell - path[i - 1] != path[i + 1] - cell {
                    corners.push(cell);
                }
            }
            pieces.push(Piece {
                bounds,
                corners,
                power: u8::from(t > 0 && flags & 128 != 0),
                d: path[0] - path[1],
                path,
                blockers: vec![],
            });
        }
        assert!(!grid.contains(&usize::MAX));
        for p in &mut pieces {
            let mut j = p.path[0];
            let mut dist = 0;
            while let Some(next) = step(j, p.d, w, h) {
                j = next;
                dist += 1;
                let i = grid[j as usize];
                if !p.blockers.iter().any(|v| v.0 == i) {
                    p.blockers.push((i, dist))
                }
            }
            if p.blockers.is_empty() {
                exits += 1
            }
        }
        let n = pieces.len();
        for power in 2..=6 {
            if !ORDER[..t].contains(&power) {
                continue;
            }
            let mid = n * match power {
                5 => 27,
                2 => 68,
                3 => 45,
                _ => 53,
            } / 100;
            for off in 0..n {
                let i = if off % 2 == 0 {
                    mid + off / 2
                } else {
                    mid.wrapping_sub((off + 1) / 2)
                };
                if i >= n || pieces[i].power != 0 {
                    continue;
                }
                let blocks = &pieces[i].blockers;
                if blocks.is_empty()
                    || power == 6 && blocks.len() < 2
                    || power == 4
                        && blocks.len() <= 3
                        && blocks.iter().all(|v| v.0 != i && pieces[v.0].power == 0)
                {
                    continue;
                }
                pieces[i].power = power;
                break;
            }
        }
        Self {
            w,
            h,
            grid,
            pieces,
            bends,
            longest,
            exits,
        }
    }
    pub fn white(&self, s: &Snap, i: usize) -> bool {
        s.cells[i] == 0 && self.pieces[i].power == 0
    }
    pub fn block(&self, s: &Snap, i: usize, physical: bool) -> Option<usize> {
        let p = &self.pieces[i];
        let pass = if !physical && p.power == 6 {
            if s.boost {
                2
            } else {
                1
            }
        } else {
            0
        };
        p.blockers
            .iter()
            .filter(|(k, _)| s.cells[*k] != 1)
            .nth(pass)
            .map(|v| v.1)
    }
    pub fn targets(&self, s: &Snap, i: usize) -> Vec<usize> {
        if self.pieces[i].power != 1 || s.cells[i] == 1 || self.block(s, i, true).is_some() {
            return vec![];
        }
        let head = self.pieces[i].path[0];
        let w = self.w;
        let mut list: Vec<_> = (0..self.pieces.len())
            .filter(|&j| self.white(s, j) && self.block(s, j, true).is_none())
            .collect();
        list.sort_by_key(|&j| {
            let q = self.pieces[j].path[0];
            (head % w - q % w).pow(2) + (head / w - q / w).pow(2)
        });
        list.truncate(if s.boost { 12 } else { 6 });
        list
    }
    pub fn hit(&self, s: &Snap, x: f32, y: f32) -> Option<usize> {
        let mut best = 0.61f32.powi(2);
        let mut second = 10.;
        let mut found = None;
        for row in y.floor() as i32..=y.floor() as i32 + 1 {
            for col in x.floor() as i32..=x.floor() as i32 + 1 {
                if row < 0 || row >= self.h || col < 0 || col >= self.w {
                    continue;
                }
                let i = self.grid[(row * self.w + col) as usize];
                if s.cells[i] == 1 || found == Some(i) {
                    continue;
                }
                let mut dist = 10f32;
                for ab in self.pieces[i].path.windows(2) {
                    let [a, b] = [ab[0], ab[1]];
                    let dx = (x - (a % self.w).min(b % self.w) as f32).min(0.)
                        + (x - (a % self.w).max(b % self.w) as f32).max(0.);
                    let dy = (y - (a / self.w).min(b / self.w) as f32).min(0.)
                        + (y - (a / self.w).max(b / self.w) as f32).max(0.);
                    dist = dist.min(dx * dx + dy * dy);
                }
                if dist < best {
                    if found.is_some() {
                        second = best
                    }
                    best = dist;
                    found = Some(i)
                } else {
                    second = second.min(dist)
                }
            }
        }
        found.filter(|&i| second - best >= 0.028 && (s.picks == 0 || self.white(s, i)))
    }
}
#[derive(Clone, Copy, Default)]
pub struct Motion {
    pub at: f64,
    pub block: usize,
    pub fade: bool,
    pub guarded: bool,
    pub orange_target: bool,
}
impl Motion {
    pub fn approach(self) -> f64 {
        0.048 + (self.block as f64 * 0.004).min(0.065)
    }
    pub fn duration(self) -> f64 {
        if self.block > 0 {
            self.approach() + 0.082
        } else if self.fade {
            0.2
        } else {
            0.46 / 0.85
        }
    }
}
#[derive(Default)]
pub struct Event {
    pub taken: usize,
    pub lost: bool,
    pub collision: bool,
    pub picking: bool,
    pub power: bool,
    pub capacity: usize,
    pub oranges: usize,
}
pub struct Game {
    pub hud_flash: [f64; 8],
    pub slot: usize,
    pub b: Board,
    pub s: Snap,
    pub left: usize,
    pub anim: Vec<Motion>,
    pub start: f64,
    pub end: Option<f64>,
    pub intro: f64,
    pub lesson: u8,
}
impl Game {
    pub fn new(slot: usize, id: usize, t: usize, saved: Option<Snap>, now: f64) -> Self {
        let m = mode(slot);
        let t = saved.as_ref().map_or(t, |v| v.tier);
        let b = Board::load(m, id, t);
        Self::from_board(slot, id, t, saved, now, b)
    }
    pub fn from_board(
        slot: usize,
        id: usize,
        t: usize,
        saved: Option<Snap>,
        now: f64,
        b: Board,
    ) -> Self {
        let m = mode(slot);
        let n = b.pieces.len();
        let fresh = saved.is_none();
        let s = saved.unwrap_or_else(|| Snap {
            id,
            tier: t,
            lives: 6,
            zoom: 1.,
            cells: vec![0; n],
            ..Default::default()
        });
        let lesson = if fresh && m == 0 {
            UNLOCK.iter().position(|x| *x == id).map_or(0, |i| ORDER[i])
        } else {
            0
        };
        Self {
            slot,
            b,
            left: s.left(),
            s,
            anim: vec![
                Motion {
                    at: -100.,
                    ..Default::default()
                };
                n
            ],
            start: now,
            hud_flash: [-100.; 8],
            end: None,
            intro: if fresh && m == 0 && id % 10 == 0 {
                1.2
            } else {
                0.
            },
            lesson,
        }
    }
    pub fn budget(&self) -> usize {
        if self.slot == ZEN {
            usize::MAX
        } else {
            self.s.budget(mode(self.slot))
        }
    }
    pub fn short_on_moves(&self) -> bool {
        self.budget() < self.left
    }
    pub fn exhausted(&self) -> bool {
        self.left > 0 && self.s.picks == 0 && self.budget() == 0
    }
    pub fn boss(&self) -> bool {
        mode(self.slot) == 0 && self.s.id % 10 == 0
    }
    pub fn play(&mut self, i: usize, now: f64) -> Option<Event> {
        if self.end.is_some()
            || self.lesson != 0
            || now < self.start + self.intro
            || self.s.cells[i] == 1
        {
            return None;
        }
        let picking = self.s.picks > 0;
        let mut e = Event {
            picking,
            ..Default::default()
        };
        if picking && !self.b.white(&self.s, i) {
            return None;
        }
        if let Some(hit) = self.b.block(&self.s, i, false).filter(|_| !picking) {
            let old = self.anim[i];
            if old.block > 0 && now - old.at < old.duration() {
                return None;
            }
            let guarded = self.s.cells[i] != 2 && self.s.shield > 0;
            if guarded {
                self.s.shield -= 1
            } else if self.s.cells[i] != 2 && self.slot != ZEN {
                self.s.cells[i] = 2;
                self.s.lives -= 1;
                self.s.errors += 1;
                e.lost = true
            }
            e.collision = true;
            self.anim[i] = Motion {
                at: now,
                block: hit,
                guarded,
                ..Default::default()
            };
        } else {
            if picking {
                self.s.picks -= 1
            } else {
                self.s.turns += 1
            }
            let mut source = Some(i);
            let mut batch = 0;
            while let Some(j) = source {
                let p = self.b.pieces[j].power;
                let mult = if self.s.boost { 2 } else { 1 };
                let targets = self.b.targets(&self.s, j);
                if p != 0 {
                    e.power = true;
                    self.s.boost = p == 5
                }
                let at = now + batch as f64 * 0.104;
                match p {
                    2 => self.hud_flash[6] = at,
                    3 => {
                        for heart in self.s.lives..6.min(self.s.lives + mult) {
                            self.hud_flash[heart] = at;
                        }
                    }
                    5 => self.hud_flash[7] = at,
                    _ => {}
                }
                match p {
                    1 => {
                        e.capacity += 6 * mult;
                        e.oranges += targets.len()
                    }
                    2 => self.s.shield = mult,
                    3 => self.s.lives = 6.min(self.s.lives + mult),
                    4 => self.s.picks = 3 * mult,
                    _ => {}
                }
                for (k, v) in std::iter::once(j).chain(targets).enumerate() {
                    self.s.cells[v] = 1;
                    self.left -= 1;
                    e.taken += 1;
                    self.anim[v] = Motion {
                        at: now - 0.012 + batch as f64 * 0.104 + k as f64 * 0.045,
                        fade: picking && batch == 0,
                        orange_target: k > 0 && p == 1,
                        ..Default::default()
                    };
                }
                batch += 1;
                source = if !self.s.cells.contains(&2) {
                    None
                } else {
                    (0..self.s.cells.len())
                        .find(|&k| self.s.cells[k] == 2 && self.b.block(&self.s, k, true).is_none())
                };
            }
            if self.s.picks > 0 {
                self.s.picks = self.s.picks.min(
                    (0..self.s.cells.len())
                        .filter(|&k| self.b.white(&self.s, k))
                        .count(),
                );
            }
            self.s.combo = self.s.combo.max(e.taken);
        }
        if self.left == 0 || self.exhausted() || self.s.lives == 0 {
            self.end = Some(now)
        }
        Some(e)
    }
}
#[test]
fn warning_tracks_actual_deficit() {
    let mut g = Game::new(0, 1, 0, None, 0.);
    assert!(!g.short_on_moves());
    g.left = 7;
    g.s.turns = g.s.cells.len() - 7;
    assert!(!g.short_on_moves());
    g.s.turns += 1;
    assert!(g.short_on_moves());
    g.left -= 1;
    assert!(!g.short_on_moves());
    g.slot = ZEN;
    g.left = 90;
    assert!(!g.short_on_moves());
    assert!(Game::new(0, 2000, 6, None, 0.).short_on_moves());
}
