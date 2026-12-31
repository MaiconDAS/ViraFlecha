use sha2::{Digest, Sha256};
use viraflecha::engine::*;
#[test]
fn every_opening() {
    let mut digest = Sha256::new();
    let mut count = 0;
    let mut moves = 0;
    for idx in 0..6500usize {
        let (m, id) = if idx < 2000 {
            (0, idx + 1)
        } else {
            (1 + (idx - 2000) / 1500, 1 + (idx - 2000) % 1500)
        };
        let t = tier(id);
        for powers in if m == 0 { t..=t } else { 0..=6 } {
            let mut g = Game::new(m, id, powers, None, 0.);
            let n = g.b.pieces.len();
            if m == 0 {
                let mut seen = vec![false; g.b.grid.len()];
                for (i, p) in g.b.pieces.iter().enumerate() {
                    for &cell in &p.path {
                        let j = cell as usize;
                        assert!(!seen[j]);
                        assert_eq!(g.b.grid[j], i);
                        seen[j] = true;
                    }
                }
                assert!(seen.iter().all(|x| *x));
                assert_eq!(goal(m, id, powers), METRICS[idx][4]);
            }
            assert_eq!(n, METRICS[idx][8]);
            digest.update((n as u16).to_le_bytes());
            digest.update([goal(m, id, powers) as u8]);
            digest.update(g.b.pieces.iter().map(|p| p.power).collect::<Vec<_>>());
            assert!((2..=3).contains(&g.b.exits));
            let start = g.s.clone();
            for first in (0..n)
                .filter(|&i| g.b.pieces[i].blockers.is_empty())
                .collect::<Vec<_>>()
            {
                g.s = start.clone();
                g.left = n;
                g.end = None;
                g.lesson = 0;
                for i in std::iter::once(first).chain(0..n) {
                    if g.s.cells[i] == 1 {
                        continue;
                    }
                    let event = g
                        .play(i, 10.)
                        .unwrap_or_else(|| panic!("stage {idx} tier {powers} at {i}"));
                    assert!(!event.collision);
                    while g.s.picks > 0 {
                        let j = (0..n).find(|&q| g.b.white(&g.s, q)).unwrap();
                        assert!(g.play(j, 10.).unwrap().picking)
                    }
                }
                assert_eq!(g.left, 0);
                count += 1;
                moves += g.s.turns;
            }
        }
    }
    // Campaign 5 and original free play: arrow counts, limits and power IDs in map order.
    assert_eq!(
        format!("{:X}", digest.finalize()),
        "45726932FD13B27A1C6DB25DFA493994374CB49F8CAAF13E422C39D3E0A60E28"
    );
    println!("{count} routes, {moves} moves");
}
#[test]
fn collisions() {
    let mut g = Game::new(0, 1400, 6, None, 0.);
    g.lesson = 0;
    let i = (0..g.s.cells.len())
        .find(|&i| g.b.white(&g.s, i) && g.b.block(&g.s, i, false).is_some())
        .unwrap();
    g.s.shield = 1;
    assert!(!g.play(i, 2.).unwrap().lost);
    assert_eq!(g.s.lives, 6);
    assert_eq!(g.s.cells[i], 0);
    assert!(g.play(i, 4.).unwrap().lost);
    assert!(!g.play(i, 5.).unwrap().lost);
    assert_eq!(g.s.lives, 5);
    for j in 0..i {
        if g.s.cells[j] == 0 {
            g.play(j, 7.);
        }
    }
    assert_eq!(g.s.cells[i], 1);
}
