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
    std::fs::remove_dir(dir).unwrap();
}
#[test]
#[ignore = "requires external compatibility fixtures"]
fn compatibility() {
    let dir = std::path::PathBuf::from(std::env::var_os("VF_FIXTURES").unwrap());
    let p = unpack(&std::fs::read(dir.join("legacy.vfsave")).unwrap()).unwrap();
    assert_eq!(p.level, 25);
    assert_eq!(p.name, "João 李");
    assert!(p.runs[..3].iter().all(Option::is_some));
    std::fs::write(dir.join("roundtrip.vfsave"), pack(&p.encode())).unwrap();
    let f = read(&dir.join("profile")).unwrap();
    assert!(Profile::decode(&f).is_some());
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
