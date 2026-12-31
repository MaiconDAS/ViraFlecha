use viraflecha::save::*;
#[test]
fn backup_and_shutdown() {
    let dir = std::env::temp_dir().join(format!(
        "vf-test-{}-{}",
        std::process::id(),
        rand::random::<u64>()
    ));
    let (store, mut p) = Store::open(dir.clone()).unwrap();
    p.name = "João 李".into();
    p.level = 25;
    p.top = 24;
    store.push(&p);
    p.pref[5] = 68;
    store.push(&p);
    drop(store);
    let parts = read(&dir).unwrap();
    let mut b = pack(&parts);
    let q = unpack(&b).unwrap();
    assert_eq!(q.level, 25);
    assert_eq!(q.name, p.name);
    assert_eq!(q.pref, p.pref);
    b[42] ^= 1;
    assert!(unpack(&b).is_none());
    assert!(unpack(&b[..95]).is_none());
    for i in 0..15 {
        if parts[i].is_some() {
            std::fs::remove_file(file(&dir, i)).unwrap()
        }
    }
    std::fs::remove_file(dir.join("ViraFlecha5.initialized")).unwrap();
    std::fs::remove_dir(dir).unwrap();
}
#[test]
fn clean_upgrade_and_recover() {
    use std::fs;
    let dir = std::env::temp_dir().join(format!("vf-upgrade-{}", rand::random::<u64>()));
    fs::create_dir(&dir).unwrap();
    let old = dir.join("Fluxo-campanha100.txt");
    fs::write(&old, b"999").unwrap();
    let (store, mut p) = Store::open(dir.clone()).unwrap();
    assert!(!old.exists());
    assert_eq!(p.level, 1);
    assert!(p.name.is_empty());
    drop(store);
    p.name = "Ana".into();
    p.level = 3;
    p.top = 2;
    let b = pack(&p.encode());
    fs::write(dir.join("ViraFlecha5.pending"), &b).unwrap();
    for _ in 0..2 {
        let (store, q) = Store::open(dir.clone()).unwrap();
        assert_eq!(q.name, "Ana");
        assert_eq!(q.level, 3);
        drop(store);
    }
    assert!(!dir.join("ViraFlecha5.pending").exists());
    fs::remove_dir_all(dir).unwrap();
}

#[test]
fn resume_halfway_and_finish_last_boss() {
    use viraflecha::engine::*;
    let mut profile = Profile {
        level: 2000,
        top: 1999,
        name: "Alex".into(),
        ..Profile::default()
    };
    let mut game = Game::new(0, 2000, 6, None, 0.);
    let n = game.left;
    let mut resumed = false;
    for i in 0..n {
        if game.s.cells[i] == 1 {
            continue;
        }
        let e = game.play(i, 10.).unwrap();
        profile.record(&game, &e);
        while game.s.picks > 0 {
            let j = (0..n).find(|&k| game.b.white(&game.s, k)).unwrap();
            let e = game.play(j, 10.).unwrap();
            profile.record(&game, &e);
        }
        if !resumed && game.left * 2 <= n {
            let mut half = game.s.clone();
            half.lives = 6;
            game.s.lives = 3;
            game.s.zoom = 2.5;
            game.s.pan = [1., -1.];
            profile.runs[0] = Some(game.s.clone());
            profile.runs[1] = Some(half);
            profile = unpack(&pack(&profile.encode())).unwrap();
            let live = profile.runs[0].as_ref().unwrap();
            assert_eq!((live.lives, live.zoom, live.pan), (3, 2.5, [1., -1.]));
            let old = game.s;
            game = Game::new(0, 2000, 6, profile.runs[1].take(), 9.);
            assert_eq!(game.s.cells, old.cells);
            assert_eq!(game.s.turns, old.turns);
            assert_eq!(game.s.lives, 6);
            assert_eq!(game.s.zoom, 1.);
            resumed = true;
        }
    }
    assert!(resumed);
    assert_eq!(game.left, 0);
    assert_eq!((profile.level, profile.top), (1, 2000));
    assert_eq!(profile.book[&2000].0, 3);
}
#[test]
fn trails_follow_campaign_progress_and_migrate_old_preferences() {
    let mut p = Profile::default();
    p.name = "Alex".into();
    let mut files = p.encode();
    files[1] = Some(b"0\n0\n0\n0\n0\n45\n0\n0\n0\n0\n0".to_vec());
    assert_eq!(Profile::decode(&files).unwrap().pref[11], 1);
    for (top, id, expected) in [
        (0, 0, 0),
        (9, 2, 1),
        (10, 2, 2),
        (1799, 8, 1),
        (1800, 8, 8),
        (2000, 99, 1),
    ] {
        p.top = top;
        p.pref[11] = id;
        let q = unpack(&pack(&p.encode())).unwrap();
        assert_eq!(q.pref[11], expected);
    }
}
#[test]
fn new_modes_and_stars() {
    use viraflecha::engine::*;
    let mut p = Profile::default();
    p.name = "Ana".into();
    let mut g = Game::new(0, 1, 0, None, 0.);
    p.plus.start(0, 1, 2);
    assert_eq!(p.plus.stars(&g), 3);
    g.s.errors = 1;
    assert_eq!(p.plus.stars(&g), 2);
    p.plus.start(0, 1, 1);
    assert_eq!(p.plus.stars(&g), 1);
    p.plus.daily = 21500;
    let id = daily_id(p.plus.daily);
    assert_ne!(id, daily_id(21501));
    p.runs[10] = Some(Game::new(DAILY, id, 0, None, 0.).s);
    let mut z = Game::new(ZEN, 20, 0, None, 0.);
    let i = (0..z.s.cells.len())
        .find(|&i| z.b.block(&z.s, i, false).is_some())
        .unwrap();
    for n in 2..12 {
        assert!(!z.play(i, n as f64).unwrap().lost);
    }
    assert_eq!(z.s.lives, 6);
    assert_eq!(z.budget(), usize::MAX);
    p.runs[12] = Some(z.s.clone());
    p.plus.volumes = [70, 90, 30];
    p.plus.symbols = true;
    let q = unpack(&pack(&p.encode())).unwrap();
    assert_eq!(q.plus.volumes, p.plus.volumes);
    assert!(q.plus.symbols);
    assert_eq!(q.runs[10].as_ref().unwrap().id, id);
    assert_eq!(q.runs[12].as_ref().unwrap().id, 20);
    for i in 0..z.s.cells.len() {
        if z.s.cells[i] != 1 {
            let e = z.play(i, 22.).unwrap();
            p.record(&z, &e)
        }
    }
    assert_eq!(p.plus.zen_wins, 1);
    assert_eq!(p.level, 1);
    assert!(p.book.is_empty());
}
#[test]
fn chapter_progress_replays_and_roundtrip() {
    use viraflecha::engine::*;
    let mut p = Profile {
        level: 12,
        top: 11,
        name: "Ana".into(),
        ..Default::default()
    };
    p.runs[0] = Some(Game::new(0, 12, tier(12), None, 0.).s);
    assert_eq!(p.chapter_score(1), (0, 0));
    for id in 1..=11 {
        p.book.insert(id, (3, 100, 60.));
    }
    p.book.insert(2, (1, 96, 43.));
    p.book.insert(11, (2, 80, 35.));
    assert_eq!(p.chapter_score(10), (28, 10));
    assert_eq!(p.chapter_score(11), (2, 1));
    assert_eq!(p.next_imperfect(12), Some(2));
    assert_eq!(p.next_imperfect(2), Some(11));
    for errors in [1, 0, 2] {
        let mut g = Game::new(4, 2, 0, None, 0.);
        p.plus.start(4, 2, 2);
        g.s.errors = errors;
        g.s.elapsed = 55.;
        for i in 0..g.s.cells.len() {
            if g.s.cells[i] != 1 {
                let e = g.play(i, 10.).unwrap();
                p.record(&g, &e);
            }
        }
        assert_eq!(g.left, 0);
        p = unpack(&pack(&p.encode())).unwrap();
        assert_eq!(p.chapter_score(1), (if errors == 1 { 29 } else { 30 }, 10));
        assert_eq!(p.level, 12);
        assert_eq!(p.top, 11);
        assert_eq!(p.runs[0].as_ref().unwrap().id, 12);
        assert_eq!(p.book[&2].2, 43.);
    }
    assert_eq!(p.next_imperfect(11), Some(11));
    p.book.insert(11, (3, 80, 35.));
    assert_eq!(p.next_imperfect(11), None);
    p.book.insert(2000, (2, 2300, 980.));
    assert_eq!(p.chapter_score(1991), (2, 1));
}
