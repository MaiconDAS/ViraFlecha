//! Campaign 5 profile and VFS2 backup codec, shared by all front ends.
use crate::engine::*;
use chrono::{Datelike, Local};
use sha2::{Digest, Sha256};
use std::{
    collections::BTreeMap,
    fs,
    io::{self, Write},
    path::{Path, PathBuf},
    sync::mpsc,
    thread,
};
pub type Parts = [Option<Vec<u8>>; 15];
pub fn today() -> usize {
    Local::now().date_naive().num_days_from_ce() as usize - 1
}
pub fn file(root: &Path, i: usize) -> PathBuf {
    root.join(format!("ViraFlecha5.{i}"))
}
fn legacy_file(root: &Path, i: usize) -> PathBuf {
    let tail = match i {
        0 => return root.join("Fluxo-campanha100.txt"),
        1 => String::new(),
        2 => ".name".into(),
        3 => ".stats3".into(),
        4 => ".book3".into(),
        _ => format!(
            ".{}.{}",
            if i % 2 == 1 { "run3" } else { "half2" },
            (i - 5) / 2
        ),
    };
    root.join(format!("Fluxo-campanha100.txt.viraflecha{tail}"))
}
pub fn read(root: &Path) -> io::Result<Parts> {
    let mut data = Parts::default();
    for (i, v) in data.iter_mut().enumerate() {
        let f = file(root, i);
        if f.try_exists()? {
            *v = Some(fs::read(f)?)
        }
    }
    Ok(data)
}
struct Read<'a>(&'a [u8]);
impl<'a> Read<'a> {
    fn bytes(&mut self, n: usize) -> Option<&'a [u8]> {
        let (v, next) = self.0.split_at_checked(n)?;
        self.0 = next;
        Some(v)
    }
    fn int(&mut self) -> Option<usize> {
        Some(u32::from_le_bytes(self.bytes(4)?.try_into().ok()?) as usize)
    }
    fn byte(&mut self) -> Option<usize> {
        Some(self.bytes(1)?[0] as usize)
    }
    fn time(&mut self) -> Option<f64> {
        let v = f64::from_le_bytes(self.bytes(8)?.try_into().ok()?);
        (0.0..1e11).contains(&v).then_some(v)
    }
    fn float(&mut self) -> Option<f32> {
        let v = f32::from_le_bytes(self.bytes(4)?.try_into().ok()?);
        (v.abs() < 1e5).then_some(v)
    }
}
fn ints(data: &mut Vec<u8>, values: &[usize]) {
    for &i in values {
        data.extend((i as u32).to_le_bytes())
    }
}
pub fn pack(data: &Parts) -> Vec<u8> {
    let mut out = b"VFS2".to_vec();
    for v in data {
        if let Some(b) = v {
            ints(&mut out, &[b.len()]);
            out.extend(b)
        } else {
            out.extend([255; 4])
        }
    }
    out.extend(Sha256::digest(&out));
    out
}
pub fn unpack(bytes: &[u8]) -> Option<Profile> {
    if !(96..=1048576).contains(&bytes.len()) {
        return None;
    }
    let (payload, tag) = bytes.split_at(bytes.len() - 32);
    if &Sha256::digest(payload)[..] != tag {
        return None;
    }
    let mut rd = Read(payload);
    if rd.bytes(4)? != b"VFS2" {
        return None;
    }
    let mut files = Parts::default();
    for f in &mut files {
        let len = rd.int()?;
        if len == u32::MAX as usize {
            continue;
        }
        if len > 131072 {
            return None;
        }
        *f = Some(rd.bytes(len)?.to_vec())
    }
    if !rd.0.is_empty() || files[2].is_none() {
        return None;
    }
    let p = Profile::decode(&files)?;
    (!p.name.is_empty()).then_some(p)
}
pub fn export(folder: &Path, data: &Parts, auto: bool) -> io::Result<PathBuf> {
    let mut copy = data.clone();
    copy[2].get_or_insert_with(|| b"ViraFlecha".to_vec());
    let f = folder.join(format!(
        "ViraFlecha-{}{}-{:04x}.vfsave",
        if auto { "auto-" } else { "" },
        Local::now().format("%Y%m%d-%H%M%S"),
        rand::random::<u16>()
    ));
    let mut fd = fs::File::create_new(&f)?;
    fd.write_all(&pack(&copy))?;
    fd.sync_all()?;
    Ok(f)
}
impl Snap {
    fn encode(&self, slot: usize, half: bool) -> Vec<u8> {
        let mut b = vec![];
        ints(
            &mut b,
            &[if half { 3 } else { 4 }, slot, self.id, self.turns],
        );
        if !half {
            ints(&mut b, &[self.lives])
        }
        ints(&mut b, &[self.errors, self.combo]);
        b.extend(self.elapsed.to_le_bytes());
        if !half {
            for f in [self.zoom, self.pan[0], self.pan[1]] {
                b.extend(f.to_le_bytes())
            }
        }
        ints(&mut b, &[self.credit]);
        b.extend([self.boost as u8, self.tier as u8]);
        if !half {
            b.push(self.picks as u8)
        }
        b.push(self.shield as u8);
        b.extend(&self.cells);
        b
    }
    fn decode(buf: &[u8], slot: usize, half: bool, top: usize) -> Option<Self> {
        let mut r = Read(buf);
        let v = r.int()?;
        let m = mode(slot);
        if r.int()? != slot
            || if half {
                !(1..=3).contains(&v)
            } else {
                !(3..=4).contains(&v)
            }
        {
            return None;
        }
        let id = r.int()?;
        if id == 0 || id > if m == 0 { 2000 } else { 1500 } {
            return None;
        }
        let mut s = Snap {
            id,
            turns: r.int()?,
            lives: if half { 6 } else { r.int()? },
            errors: r.int()?,
            combo: r.int()?,
            elapsed: r.time()?,
            zoom: 1.,
            ..Default::default()
        };
        if !half {
            s.zoom = r.float()?;
            s.pan = [r.float()?, r.float()?]
        }
        if v >= 2 {
            s.credit = r.int()?;
            s.boost = r.byte()? != 0;
            s.tier = r.byte()?
        }
        if half && v == 3 || !half && v == 4 {
            if !half {
                s.picks = r.byte()?
            }
            s.shield = r.byte()?
        } else {
            s.tier = tier(if m == 0 { id } else { top });
            if s.tier < 6 {
                s.boost = false
            }
        }
        let n = METRICS[stage_index(m, id)][8];
        s.cells = r.bytes(n)?.to_vec();
        if !r.0.is_empty()
            || s.tier > 6
            || s.picks > 6
            || s.shield > 2
            || s.credit > 4
            || s.combo > n
            || s.turns > n - s.left()
            || s.left() == 0
            || s.cells.iter().any(|x| *x > 2)
            || !(1..=6).contains(&s.lives)
            || !(0.5..=5.).contains(&s.zoom)
            || s.turns > n + s.credit - goal(m, id, s.tier)
            || s.budget(m) == 0 && s.picks == 0
            || half && s.left() * 2 > n
        {
            return None;
        }
        if s.picks > 0 {
            let b = Board::load(m, id, s.tier);
            if (0..n).filter(|&k| b.white(&s, k)).count() < s.picks
                || !b
                    .pieces
                    .iter()
                    .enumerate()
                    .any(|(i, p)| p.power == 4 && s.cells[i] == 1)
            {
                return None;
            }
        }
        Some(s)
    }
}
#[derive(Default, Clone)]
pub struct Stats {
    pub time: f64,
    pub win: f64,
    pub course: f64,
    pub n: [usize; 10],
}
impl Stats {
    fn read(r: &mut Read) -> Option<Self> {
        let mut s = Stats {
            time: r.time()?,
            win: r.time()?,
            course: r.time()?,
            ..Default::default()
        };
        for n in &mut s.n {
            *n = r.int()?
        }
        Some(s)
    }
    fn encode(&self, b: &mut Vec<u8>) {
        for t in [self.time, self.win, self.course] {
            b.extend(t.to_le_bytes())
        }
        ints(b, &self.n)
    }
    pub fn track(&mut self, g: &Game, e: &Event) {
        let n = &mut self.n;
        if !e.picking {
            if e.collision {
                n[1] += 1;
                n[2] = 0
            } else {
                n[0] += 1;
                n[2] += 1;
                n[3] = n[3].max(n[2])
            }
        }
        n[4] += e.taken;
        n[5] += e.capacity;
        n[6] += e.oranges;
        if g.left == 0 {
            n[7] += 1;
            self.win += g.s.elapsed;
            if g.slot == 0 {
                n[8] += 1;
                n[9] += g.s.cells.len();
                self.course += g.s.elapsed
            }
        }
    }
}
#[derive(Clone)]
pub struct Progress {
    pub reduced: bool,
    pub symbols: bool,
    pub accent: usize,
    pub title: usize,
    pub volumes: [usize; 3],
    pub daily: usize,
    pub daily_time: f64,
    pub daily_wins: usize,
    pub zen_wins: usize,
    pub secrets: usize,
    pub runs: [[usize; 3]; 7], // checkpoint used, current streak, best streak
    pub records: BTreeMap<usize, [usize; 3]>, // starts, minimum errors + 1, best streak
}
impl Default for Progress {
    fn default() -> Self {
        Self {
            reduced: false,
            symbols: false,
            accent: 0,
            title: 0,
            volumes: [100; 3],
            daily: 0,
            daily_time: 0.,
            daily_wins: 0,
            zen_wins: 0,
            secrets: 0,
            runs: [[0; 3]; 7],
            records: BTreeMap::new(),
        }
    }
}
impl Progress {
    fn encode(&self, b: &mut Vec<u8>) {
        ints(
            b,
            &[
                self.reduced as usize,
                self.symbols as usize,
                self.accent,
                self.title,
                self.daily,
                self.daily_wins,
                self.zen_wins,
                self.secrets,
            ],
        );
        ints(b, &self.volumes);
        b.extend(self.daily_time.to_le_bytes());
        for run in self.runs {
            ints(b, &run)
        }
        ints(b, &[self.records.len()]);
        for (&id, row) in &self.records {
            ints(b, &[id]);
            ints(b, row)
        }
    }
    fn decode(r: &mut Read) -> Option<Self> {
        let mut p = Self {
            reduced: r.int()? != 0,
            symbols: r.int()? != 0,
            accent: r.int()?,
            title: r.int()?,
            daily: r.int()?,
            daily_wins: r.int()?,
            zen_wins: r.int()?,
            secrets: r.int()?,
            volumes: [r.int()?, r.int()?, r.int()?],
            daily_time: r.time()?,
            ..Default::default()
        };
        if p.volumes.iter().any(|&x| x > 100) || p.accent > 4 || p.title > 4 {
            return None;
        }
        for run in &mut p.runs {
            *run = [r.int()?, r.int()?, r.int()?];
        }
        let count = r.int()?;
        if count > 2000 {
            return None;
        }
        for _ in 0..count {
            let id = r.int()?;
            if !(1..=2000).contains(&id) {
                return None;
            }
            p.records.insert(id, [r.int()?, r.int()?, r.int()?]);
        }
        Some(p)
    }
    pub fn start(&mut self, slot: usize, id: usize, action: usize) {
        if action == 2 {
            self.runs[slot] = [0; 3];
            if mode(slot) == 0 {
                self.records.entry(id).or_default()[0] += 1;
            }
        }
        if action == 1 {
            self.runs[slot] = [1, 0, self.runs[slot][2]];
        }
    }
    pub fn stars(&self, g: &Game) -> usize {
        if self.runs[g.slot][0] != 0 {
            1
        } else if g.s.errors == 0 {
            3
        } else {
            2
        }
    }
    pub fn track(&mut self, g: &Game, e: &Event) {
        let row = &mut self.runs[g.slot];
        row[1] = if e.collision { 0 } else { row[1] + 1 };
        row[2] = row[2].max(row[1]);
        if g.slot != ZEN && row[2] >= 25 {
            self.secrets |= 1;
        }
        if g.slot != ZEN && e.taken >= 7 {
            self.secrets |= 2;
        }
        if g.left != 0 {
            return;
        }
        if g.boss() && g.s.errors == 0 && row[0] == 0 {
            self.secrets |= 4;
        }
        if g.slot == DAILY {
            if self.daily_time == 0. {
                self.daily_wins += 1;
            }
            if self.daily_time == 0. || g.s.elapsed < self.daily_time {
                self.daily_time = g.s.elapsed.max(0.001)
            }
        }
        if g.slot == ZEN {
            self.zen_wins += 1;
        }
        if mode(g.slot) == 0 {
            let best = self.records.entry(g.s.id).or_default();
            if best[1] == 0 || g.s.errors + 1 < best[1] {
                best[1] = g.s.errors + 1;
            }
            best[2] = best[2].max(row[2]);
        }
    }
}
#[derive(Clone)]
pub struct Profile {
    pub plus: Progress,
    pub name: String,
    pub level: usize,
    pub top: usize,
    pub pref: [usize; 12],
    pub book: BTreeMap<usize, (usize, usize, f64)>,
    pub stats: Stats,
    pub days: BTreeMap<usize, Stats>,
    pub runs: [Option<Snap>; 14],
}
impl Default for Profile {
    fn default() -> Self {
        Self {
            plus: Progress::default(),
            name: String::new(),
            level: 1,
            top: 0,
            pref: [0, 0, 0, 0, 0, 45, 0, 0, 0, 0, 0, 1],
            book: BTreeMap::new(),
            stats: Stats::default(),
            days: BTreeMap::new(),
            runs: Default::default(),
        }
    }
}
fn text(b: &[u8]) -> Option<&str> {
    Some(
        std::str::from_utf8(b)
            .ok()?
            .trim_start_matches('\u{feff}')
            .trim(),
    )
}
pub fn valid(name: &str) -> bool {
    !name.trim().is_empty()
        && name.encode_utf16().count() <= 24
        && !name.chars().any(char::is_control)
}
impl Profile {
    pub fn decode(data: &Parts) -> Option<Self> {
        let mut p = Self::default();
        if let Some(b) = &data[0] {
            p.level = text(b)?.parse::<usize>().ok()?.clamp(1, 2000)
        }
        p.top = p.level - 1;
        if let Some(b) = &data[1] {
            for (i, line) in text(b)?.lines().enumerate() {
                *p.pref.get_mut(i)? = line.trim().parse().ok()?
            }
        }
        if p.pref[5] > 100 || p.pref[8] >= 10 || p.pref[9] >= 17 {
            return None;
        }
        if let Some(b) = &data[2] {
            p.name = text(b)?.into();
            if !valid(&p.name) {
                return None;
            }
        }
        if let Some(b) = &data[3] {
            let mut r = Read(b);
            p.stats = Stats::read(&mut r)?;
            let count = r.int()?;
            if count > 31 {
                return None;
            }
            for _ in 0..count {
                p.days.insert(r.int()?, Stats::read(&mut r)?);
            }
            if r.0.is_empty() {
                p.stats.n[5] *= 8;
                for day in p.days.values_mut() {
                    day.n[5] *= 8
                }
            } else if r.0[0] == 2 {
                r.byte()?;
                p.plus = Progress::decode(&mut r)?;
                for i in 10..14 {
                    let n = r.int()?;
                    if n > 0 {
                        let s = Snap::decode(r.bytes(n)?, i / 2, i % 2 == 1, p.level)?;
                        if i / 2 == DAILY && (s.id != daily_id(p.plus.daily) || s.tier != 0) {
                            return None;
                        }
                        p.runs[i] = Some(s);
                    }
                }
                if !r.0.is_empty() {
                    return None;
                }
            } else if r.0 != [1] {
                return None;
            }
        }
        if let Some(b) = &data[4] {
            let mut r = Read(b);
            let top = r.int()?;
            let count = r.int()?;
            if top > 2000 || count > 2000 {
                return None;
            }
            p.top = p.top.max(top);
            for _ in 0..count {
                let id = r.int()?;
                let stars = r.int()?;
                if !(1..=2000).contains(&id) || !(1..=3).contains(&stars) {
                    return None;
                }
                p.book.insert(id, (stars, r.int()?, r.time()?));
            }
            if !r.0.is_empty() {
                return None;
            }
        }
        if p.pref[11] >= crate::trails::available(p.top) {
            p.pref[11] = 1;
        }
        for i in 0..10 {
            if let Some(b) = &data[i + 5] {
                let s = Snap::decode(b, i / 2, i % 2 == 1, p.top + 1)?;
                if i < 2 && s.id != p.level || i >= 8 && s.id > p.top {
                    continue;
                }
                p.runs[i] = Some(s)
            }
        }
        Some(p)
    }
    pub fn encode(&self) -> Parts {
        let mut files = Parts::default();
        files[0] = Some(self.level.to_string().into_bytes());
        // Preserve the 3.3/4.0 format whenever there is no custom selection.
        let count = if self.pref[11] == 1 { 11 } else { 12 };
        files[1] = Some(
            self.pref[..count]
                .iter()
                .map(usize::to_string)
                .collect::<Vec<_>>()
                .join("\r\n")
                .into_bytes(),
        );
        if !self.name.is_empty() {
            files[2] = Some(self.name.as_bytes().to_vec())
        }
        let mut stats = Vec::new();
        self.stats.encode(&mut stats);
        ints(&mut stats, &[self.days.len()]);
        for (day, s) in &self.days {
            ints(&mut stats, &[*day]);
            s.encode(&mut stats)
        }
        stats.push(2);
        self.plus.encode(&mut stats);
        for i in 10..14 {
            let b = self.runs[i]
                .as_ref()
                .map(|s| s.encode(i / 2, i % 2 == 1))
                .unwrap_or_default();
            ints(&mut stats, &[b.len()]);
            stats.extend(b);
        }
        files[3] = Some(stats);
        let mut book = vec![];
        ints(&mut book, &[self.top, self.book.len()]);
        for (&id, &(stars, moves, time)) in &self.book {
            ints(&mut book, &[id, stars, moves]);
            book.extend(time.to_le_bytes())
        }
        files[4] = Some(book);
        for (i, v) in self.runs[..10].iter().enumerate() {
            files[i + 5] = v.as_ref().map(|s| s.encode(i / 2, i % 2 == 1))
        }
        files
    }
    /// (best stars earned, completed stages) for the chapter containing id.
    pub fn chapter_score(&self, id: usize) -> (usize, usize) {
        let first = (id - 1) / 10 * 10 + 1;
        self.book
            .range(first..=first + 9)
            .fold((0, 0), |(sum, count), (_, r)| (sum + r.0, count + 1))
    }
    pub fn next_imperfect(&self, after: usize) -> Option<usize> {
        self.book
            .range(after + 1..)
            .chain(self.book.range(..=after))
            .find_map(|(&id, r)| (r.0 < 3 && id <= self.top).then_some(id))
    }
    pub fn record(&mut self, g: &Game, e: &Event) {
        self.plus.track(g, e);
        if g.slot >= DAILY {
            return;
        }
        self.stats.track(g, e);
        self.days.entry(today()).or_default().track(g, e);
        if g.left != 0 {
            return;
        }
        let s = &g.s;
        self.pref[1] += 1;
        self.pref[2] += usize::from(s.errors == 0);
        self.pref[3] += s.cells.len();
        self.pref[4] = self.pref[4].max(s.combo);
        if mode(g.slot) == 0 {
            let x = self.book.entry(s.id).or_insert((0, usize::MAX, f64::MAX));
            x.0 = x.0.max(self.plus.stars(g));
            x.1 = x.1.min(s.turns);
            x.2 = x.2.min(s.elapsed);
            if g.slot == 0 {
                self.top = self.top.max(s.id);
                self.level = s.id % 2000 + 1;
                if g.boss() {
                    self.pref[10] = (self.pref[10] + 1).min(200)
                }
            }
        }
    }
}
fn install(root: &Path, old: &mut Parts, new: Parts) -> io::Result<()> {
    for (i, part) in new.into_iter().enumerate() {
        if part == old[i] {
            continue;
        }
        let f = file(root, i);
        if let Some(bytes) = &part {
            let tmp = root.join(format!(".vf-{i}-{}.tmp", std::process::id()));
            fs::write(&tmp, bytes)?;
            fs::rename(tmp, f)?;
        } else if f.try_exists()? {
            fs::remove_file(f)?
        }
        old[i] = part;
    }
    Ok(())
}
// Replay a complete, checksummed save if shutdown interrupts a multi-file write.
fn journal(root: &Path, old: &mut Parts, new: Parts) -> io::Result<()> {
    if *old == new {
        return Ok(());
    }
    let pending = root.join("ViraFlecha5.pending");
    let tmp = root.join(format!(".vf-save-{}.tmp", std::process::id()));
    fs::write(&tmp, pack(&new))?;
    fs::rename(tmp, &pending)?;
    install(root, old, new)?;
    fs::remove_file(pending)
}
pub struct Store {
    tx: Option<mpsc::Sender<Parts>>,
    worker: Option<thread::JoinHandle<()>>,
    pub failed: std::sync::Arc<std::sync::atomic::AtomicBool>,
}
impl Store {
    pub fn open(root: PathBuf) -> io::Result<(Self, Profile)> {
        fs::create_dir_all(&root)?;
        let marker = root.join("ViraFlecha5.initialized");
        if !marker.try_exists()? {
            for i in 0..15 {
                let old = legacy_file(&root, i);
                if old.try_exists()? {
                    fs::remove_file(old)?;
                }
            }
            #[cfg(target_os = "android")]
            if root.join("device.v1").try_exists()? {
                fs::remove_file(root.join("device.v1"))?;
            }
            fs::write(marker, b"5")?;
        }
        let mut last = read(&root)?;
        if let Ok(raw) = fs::read(root.join("ViraFlecha5.pending")) {
            if let Some(p) = unpack(&raw) {
                install(&root, &mut last, p.encode())?;
                fs::remove_file(root.join("ViraFlecha5.pending"))?;
            }
        }
        let profile = Profile::decode(&last).ok_or_else(|| {
            io::Error::new(
                io::ErrorKind::InvalidData,
                "ViraFlecha: save inválido. Os dados originais foram preservados.",
            )
        })?;
        let (tx, rx) = mpsc::channel();
        let failed = std::sync::Arc::new(std::sync::atomic::AtomicBool::new(false));
        let error = failed.clone();
        let worker = thread::spawn(move || {
            while let Ok(mut next) = rx.recv() {
                for newer in rx.try_iter() {
                    next = newer
                }
                let result = journal(&root, &mut last, next);
                error.store(result.is_err(), std::sync::atomic::Ordering::Relaxed);
            }
        });
        Ok((
            Self {
                tx: Some(tx),
                worker: Some(worker),
                failed,
            },
            profile,
        ))
    }
    pub fn push(&self, p: &Profile) {
        let _ = self.tx.as_ref().unwrap().send(p.encode());
    }
}
impl Drop for Store {
    fn drop(&mut self) {
        self.tx.take();
        if let Some(j) = self.worker.take() {
            let _ = j.join();
        }
    }
}
