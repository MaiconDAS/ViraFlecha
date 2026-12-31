//! Public release metadata is authenticated before use. No URLs from the manifest.
use crate::view::View;
use eframe::egui;
use ring::signature::{UnparsedPublicKey, ED25519};
use sha2::{Digest, Sha256};
use std::{
    fs,
    io::{Read, Write},
    path::{Path, PathBuf},
    sync::{
        atomic::{AtomicUsize, Ordering},
        mpsc::{channel, Receiver, TryRecvError},
        Arc,
    },
    time::{Duration, SystemTime, UNIX_EPOCH},
};
const BASE: &str = "https://github.com/MaiconDAS/ViraFlecha/releases";
const VERSION: &str = env!("CARGO_PKG_VERSION");
const MAX: usize = 160_000_000;
const APK: bool = cfg!(target_os = "android");
type Result<T> = std::result::Result<T, &'static str>;
#[derive(Clone, Debug)]
struct Release {
    version: String,
    notes: Vec<String>,
    size: usize,
    hash: String,
}
fn version(s: &str) -> Option<[u32; 3]> {
    let mut parts = s.split('.');
    let mut out = [0; 3];
    for n in &mut out {
        let x = parts.next()?;
        *n = x.parse().ok()?;
        if n.to_string() != x {
            return None;
        }
    }
    parts.next().is_none().then_some(out)
}
fn parse(bytes: &[u8], key: &[u8], apk: bool) -> Option<Release> {
    let (sig, body) = bytes.split_at_checked(64)?;
    UnparsedPublicKey::new(&ED25519, key)
        .verify(body, sig)
        .ok()?;
    let m: serde_json::Value = serde_json::from_slice(body).ok()?;
    let v = m["version"].as_str()?;
    version(v)?;
    let f = &m[if apk { "android" } else { "windows" }];
    let size = usize::try_from(f["size"].as_u64()?).ok()?;
    let hash = f["sha256"].as_str()?;
    if !(1_000_000..=MAX).contains(&size)
        || hash.len() != 64
        || !hash.bytes().all(|b| b.is_ascii_hexdigit())
    {
        return None;
    }
    let notes = m["notes"]
        .as_array()?
        .iter()
        .take(3)
        .filter_map(|x| {
            x.as_str()
                .map(|s| s.chars().filter(|c| !c.is_control()).take(60).collect())
        })
        .collect();
    Some(Release {
        version: v.into(),
        notes,
        size,
        hash: hash.into(),
    })
}
fn fetch(path: &str, seconds: u64) -> Result<impl Read> {
    let agent = ureq::AgentBuilder::new()
        .https_only(true)
        .timeout_connect(Duration::from_secs(8))
        .timeout(Duration::from_secs(seconds))
        .redirects(5)
        .build();
    let response = agent
        .get(&format!("{BASE}/{path}"))
        .set("Cache-Control", "no-cache")
        .call()
        .map_err(|_| "updOffline")?;
    if response.status() != 200 {
        return Err("updOffline");
    }
    Ok(response.into_reader())
}
fn latest() -> Result<Release> {
    let mut b = vec![];
    fetch("latest/download/ViraFlecha.update", 16)?
        .take(16385)
        .read_to_end(&mut b)
        .map_err(|_| "updOffline")?;
    if b.len() > 16384 {
        return Err("updInvalid");
    }
    parse(&b, include_bytes!("../assets/update.pub"), APK).ok_or("updInvalid")
}
fn transfer(
    mut input: impl Read,
    mut file: impl Write,
    r: &Release,
    progress: &AtomicUsize,
) -> Result<()> {
    let mut digest = Sha256::new();
    let mut buf = [0; 65536];
    let mut n = 0;
    loop {
        let len = input.read(&mut buf).map_err(|_| "updOffline")?;
        if len == 0 {
            break;
        }
        n += len;
        if n > r.size {
            return Err("updInvalid");
        }
        file.write_all(&buf[..len]).map_err(|_| "updWrite")?;
        digest.update(&buf[..len]);
        progress.store(n, Ordering::Relaxed);
    }
    if n != r.size || format!("{:x}", digest.finalize()) != r.hash {
        return Err("updInvalid");
    }
    Ok(())
}
fn download(r: &Release, dir: &Path, progress: &AtomicUsize) -> Result<PathBuf> {
    let name = if APK {
        "ViraFlecha.apk"
    } else {
        "ViraFlecha.exe"
    };
    let reader = fetch(&format!("download/v{}/{name}", r.version), 240)?;
    let path = dir.join(format!("ViraFlecha-{:016x}.part", rand::random::<u64>()));
    let mut file = fs::File::create_new(&path).map_err(|_| "updWrite")?;
    let result = transfer(reader, &mut file, r, progress)
        .and_then(|_| file.sync_all().map_err(|_| "updWrite"));
    drop(file);
    if let Err(e) = result {
        let _ = fs::remove_file(&path);
        return Err(e);
    }
    Ok(path)
}
#[cfg(windows)]
fn replace(exe: &Path, new: &Path, start: impl FnOnce(&Path) -> std::io::Result<()>) -> Result<()> {
    let old = exe.with_extension(format!("{:016x}.previous", rand::random::<u64>()));
    fs::rename(exe, &old).map_err(|_| "updWrite")?;
    if fs::rename(new, exe).is_err() {
        fs::rename(&old, exe).map_err(|_| "updRestore")?;
        return Err("updWrite");
    }
    if start(exe).is_err() {
        fs::rename(&old, exe).map_err(|_| "updRestore")?;
        return Err("updWrite");
    }
    Ok(())
}
fn now() -> u64 {
    SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .unwrap_or_default()
        .as_secs()
}
enum Message {
    Checked(Release),
    Ready(PathBuf),
}
#[derive(PartialEq)]
enum State {
    Idle,
    Checking,
    Offer,
    Downloading,
    Notice(&'static str),
}
pub struct Updates {
    root: PathBuf,
    state: State,
    manual: bool,
    rx: Option<Receiver<Result<Message>>>,
    release: Option<Release>,
    progress: Arc<AtomicUsize>,
    next: u64,
}
impl Updates {
    pub fn new(root: &Path) -> Self {
        // Check only after reaching the menu. Downloads always require a separate click.
        let last = fs::read_to_string(root.join("ViraFlecha.last"))
            .ok()
            .and_then(|s| s.parse::<u64>().ok())
            .unwrap_or(0);
        Self {
            root: root.into(),
            state: State::Idle,
            manual: false,
            rx: None,
            release: None,
            progress: Default::default(),
            next: if last > now() { 0 } else { last + 86400 },
        }
    }
    fn launch(
        &mut self,
        ctx: &egui::Context,
        job: impl FnOnce() -> Result<Message> + Send + 'static,
    ) {
        let (tx, rx) = channel();
        self.rx = Some(rx);
        let ctx = ctx.clone();
        std::thread::spawn(move || {
            let _ = tx.send(job());
            ctx.request_repaint();
        });
    }
    pub fn check(&mut self, ctx: &egui::Context, manual: bool) {
        self.manual = manual;
        if self.rx.is_some() {
            return;
        }
        self.next = now() + 86400;
        self.state = State::Checking;
        self.launch(ctx, || latest().map(Message::Checked));
    }
    pub fn visible(&self) -> bool {
        self.state != State::Idle && (self.manual || self.state != State::Checking)
    }
    fn begin(&mut self, v: &View) {
        let r = self.release.as_ref().unwrap().clone();
        self.progress.store(0, Ordering::Relaxed);
        let progress = self.progress.clone();
        #[cfg(not(windows))]
        let root = self.root.clone();
        self.state = State::Downloading;
        self.launch(&v.ctx, move || {
            #[cfg(windows)]
            let root = std::env::current_exe()
                .map_err(|_| "updWrite")?
                .parent()
                .ok_or("updWrite")?
                .to_path_buf();
            download(&r, &root, &progress).map(Message::Ready)
        });
    }
    fn install(&self, path: &Path, ctx: &egui::Context) -> Result<()> {
        #[cfg(windows)]
        {
            let exe = std::env::current_exe().map_err(|_| "updWrite")?;
            replace(&exe, path, |exe| {
                std::process::Command::new(exe).spawn().map(|_| ())
            })?;
            ctx.send_viewport_cmd(egui::ViewportCommand::Close);
        }
        #[cfg(target_os = "android")]
        {
            let _ = ctx;
            fs::rename(path, self.root.join("ViraFlecha.apk")).map_err(|_| "updWrite")?;
        }
        Ok(())
    }
    // Only run on home/settings, never interrupt a board, even if a check finishes mid-game.
    pub fn poll(&mut self, ctx: &egui::Context, home: bool) -> bool {
        if home && self.state == State::Idle && now() >= self.next {
            self.check(ctx, false);
        }
        let Some(rx) = self.rx.as_ref() else {
            return false;
        };
        let result = match rx.try_recv() {
            Ok(m) => m,
            Err(TryRecvError::Empty) => return false,
            Err(_) => Err("updOffline"),
        };
        self.rx = None;
        match result {
            Ok(Message::Checked(r)) => {
                let _ = fs::write(self.root.join("ViraFlecha.last"), now().to_string());
                let skip =
                    fs::read_to_string(self.root.join("ViraFlecha.skip")).unwrap_or_default();
                if version(&r.version) <= version(VERSION) {
                    self.state = if self.manual {
                        State::Notice("updCurrent")
                    } else {
                        State::Idle
                    };
                } else if !self.manual && skip == r.version {
                    self.state = State::Idle;
                } else {
                    self.release = Some(r);
                    self.state = State::Offer
                }
            }
            Ok(Message::Ready(path)) => {
                self.state = State::Idle;
                if let Err(msg) = self.install(&path, ctx) {
                    let _ = fs::remove_file(path);
                    self.state = State::Notice(msg);
                } else {
                    return true;
                }
            }
            Err(e) => {
                self.state = if self.manual || self.state == State::Downloading {
                    State::Notice(e)
                } else {
                    State::Idle
                };
            }
        }
        false
    }
    pub fn dialog(&mut self, v: &mut View) {
        v.k = (v.area.width() / 395.)
            .min(v.area.height() / 394.)
            .min(1.35);
        v.panel(370., 372.);
        v.mark(v.pt(0., -148.), 38. * v.k);
        v.label(
            0.,
            -108.,
            335.,
            21.,
            v.fg,
            v.t(if self.state == State::Offer {
                "updAvailable"
            } else {
                "updTitle"
            }),
        );
        match self.state {
            State::Notice(key) => {
                v.label(0., -48., 315., 17., v.mint, v.t(key));
                v.label(
                    0.,
                    -4.,
                    310.,
                    15.,
                    v.muted,
                    format!("ViraFlecha  {VERSION}"),
                );
                if v.button(0., 70., 276., 48., v.t("back"), true) || v.esc {
                    self.state = State::Idle;
                }
            }
            State::Checking => {
                v.label(0., -8., 310., 17., v.muted, v.t("updChecking"));
                if v.esc || v.button(0., 86., 280., 48., v.t("back"), false) {
                    self.rx = None;
                    self.state = State::Idle;
                }
            }
            State::Offer | State::Downloading => {
                let r = self.release.as_ref().unwrap();
                v.label(
                    0.,
                    -74.,
                    326.,
                    16.,
                    v.mint,
                    format!("v{}    ·    {:.1} MB", r.version, r.size as f32 / 1e6),
                );
                for (i, note) in r.notes.iter().enumerate() {
                    v.label(0., -32. + 27. * i as f32, 334., 15., v.ink, note);
                }
                if self.state == State::Downloading {
                    let t = (self.progress.load(Ordering::Relaxed) as f32 / r.size as f32).min(1.);
                    v.label(
                        0.,
                        76.,
                        310.,
                        16.,
                        v.fg,
                        format!("{}   {:.0}%", v.t("updDownload"), t * 100.),
                    );
                    let mut bar = v.rect(0., 114., 303., 6.);
                    v.fill(bar, v.soft, 3.);
                    bar.max.x = bar.min.x + bar.width() * t;
                    v.fill(bar, v.mint, 3.);
                    v.ctx.request_repaint_after(Duration::from_millis(90));
                } else if v.esc || v.button(-80., 82., 150., 49., v.t("updLater"), false) {
                    self.state = State::Idle;
                } else if v.button(80., 82., 150., 49., v.t("updYes"), true) {
                    self.begin(v);
                } else if v.button(0., 142., 310., 41., v.t("updSkip"), false) {
                    self.state = if fs::write(self.root.join("ViraFlecha.skip"), &r.version).is_ok()
                    {
                        State::Idle
                    } else {
                        State::Notice("updWrite")
                    };
                }
            }
            State::Idle => {}
        }
    }
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn rejects_invalid_tags_and_uses_numeric_order() {
        assert!(version("4.10.0") > version("4.9.9"));
        for value in ["4.1", "v4.0.0", "4.0.1/..", "4.2.3-rc", "04.0.1"] {
            assert!(version(value).is_none());
        }
    }
    #[test]
    fn signed_manifest_and_integrity() {
        use ring::signature::{Ed25519KeyPair, KeyPair};
        let pair = Ed25519KeyPair::from_seed_unchecked(&[7; 32]).unwrap();
        let file = serde_json::json!({"size":1000000,"sha256":"0".repeat(64)});
        let body =
            serde_json::json!({"version":"4.3.1","android":file,"windows":file,"notes":["ok"]})
                .to_string();
        let sig = pair.sign(body.as_bytes());
        let mut wire = [sig.as_ref(), body.as_bytes()].concat();
        let key = pair.public_key().as_ref();
        let mut r = parse(&wire, key, true).unwrap();
        assert!(parse(&wire, key, false).is_some());
        wire[65] ^= 1;
        assert!(parse(&wire, key, true).is_none());
        r.size = 3;
        r.hash = format!("{:x}", Sha256::digest(b"abc"));
        for data in ["abc", "ab", "abcd", "abd"] {
            assert_eq!(
                transfer(
                    data.as_bytes(),
                    std::io::sink(),
                    &r,
                    &AtomicUsize::default()
                )
                .is_ok(),
                data == "abc"
            );
        }
    }
    #[cfg(windows)]
    #[test]
    fn failed_restart_restores_exe() {
        let dir = std::env::temp_dir().join(format!("vf-{}", rand::random::<u64>()));
        fs::create_dir(&dir).unwrap();
        let exe = dir.join("old.exe");
        let new = dir.join("new.exe");
        fs::write(&exe, b"old").unwrap();
        fs::write(&new, b"new").unwrap();
        assert!(replace(&exe, &new, |_| Err(std::io::Error::other("test"))).is_err());
        assert_eq!(fs::read(&exe).unwrap(), b"old");
        fs::remove_file(exe).unwrap();
        fs::remove_dir(dir).unwrap();
    }
}
#[cfg(test)]
mod integration {
    use super::*;
    #[test]
    fn daily_and_skipped_release() {
        let dir = std::env::temp_dir().join(format!("vf-{}", rand::random::<u64>()));
        fs::create_dir(&dir).unwrap();
        let ctx = egui::Context::default();
        let mut u = Updates::new(&dir);
        fs::write(dir.join("ViraFlecha.skip"), "999.0.0").unwrap();
        for manual in [false, true] {
            u.manual = manual;
            let (tx, rx) = channel();
            u.rx = Some(rx);
            tx.send(Ok(Message::Checked(Release {
                version: "999.0.0".into(),
                notes: vec![],
                hash: String::new(),
                size: 0,
            })))
            .unwrap();
            u.poll(&ctx, false);
            assert_eq!(u.visible(), manual);
        }
        assert!(Updates::new(&dir).next > now());
        for name in ["ViraFlecha.skip", "ViraFlecha.last"] {
            fs::remove_file(dir.join(name)).unwrap();
        }
        fs::remove_dir(dir).unwrap();
    }
    #[cfg(windows)]
    #[test]
    fn replace_running_copy() {
        use std::process::Command;
        let this = std::env::current_exe().unwrap();
        let name = "updates::integration::replace_running_copy";
        if this.file_name().unwrap() == "vf-sandbox.exe" {
            let part = this.with_extension("part");
            if part.is_file() {
                replace(&this, &part, |exe| {
                    assert!(Command::new(exe)
                        .args(["--exact", name])
                        .status()?
                        .success());
                    Ok(())
                })
                .unwrap();
            }
            return;
        }
        let dir = std::env::temp_dir().join(format!("vf-{}", rand::random::<u64>()));
        fs::create_dir(&dir).unwrap();
        let exe = dir.join("vf-sandbox.exe");
        fs::copy(&this, &exe).unwrap();
        fs::copy(&this, exe.with_extension("part")).unwrap();
        assert!(Command::new(&exe)
            .args(["--exact", name])
            .status()
            .unwrap()
            .success());
        assert!(exe.exists() && !exe.with_extension("part").exists());
        for f in fs::read_dir(&dir).unwrap() {
            fs::remove_file(f.unwrap().path()).unwrap();
        }
        fs::remove_dir(dir).unwrap();
    }
    #[test]
    #[ignore = "live GitHub check, opt in with VF_LIVE_RELEASE"]
    fn github() {
        let Ok(mode) = std::env::var("VF_LIVE_RELEASE") else {
            return;
        };
        if mode == "probe" {
            let mut b = String::new();
            fetch("latest/download/SHA256SUMS.txt", 30)
                .unwrap()
                .read_to_string(&mut b)
                .unwrap();
            assert!(b.contains("ViraFlecha.exe"));
            return;
        }
        if mode == "local" {
            let folder = PathBuf::from(std::env::var_os("VF_RELEASE_DIR").unwrap());
            let m = fs::read(folder.join("ViraFlecha.update")).unwrap();
            for apk in [false, true] {
                let release = parse(&m, include_bytes!("../assets/update.pub"), apk).unwrap();
                assert_eq!(release.version, VERSION);
                let f = fs::File::open(folder.join(if apk {
                    "ViraFlecha.apk"
                } else {
                    "ViraFlecha.exe"
                }))
                .unwrap();
                transfer(f, std::io::sink(), &release, &AtomicUsize::default()).unwrap();
            }
            return;
        }
        let r = latest().unwrap();
        assert_eq!(r.version, VERSION);
        let f = download(&r, &std::env::temp_dir(), &AtomicUsize::default()).unwrap();
        fs::remove_file(f).unwrap();
    }
}
