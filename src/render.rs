use crate::{engine::*, view::*};
use eframe::egui::*;
// Keep the puzzle, saves and pan vector in canonical board coordinates.
// Only the projection turns clockwise on narrow playfields.
pub struct Camera {
    pub bounds: Rect,
    pub cell: f32,
    origin: Pos2,
    center: Pos2,
    w: i32,
    turned: bool,
}
fn project(v: Vec2, turned: bool) -> Vec2 {
    if turned {
        vec2(-v.y, v.x)
    } else {
        v
    }
}
fn inverse(v: Vec2, turned: bool) -> Vec2 {
    if turned {
        vec2(v.y, -v.x)
    } else {
        v
    }
}
impl Camera {
    pub fn new(v: &View, g: &Game) -> Self {
        let (top, bottom) = v.bars();
        let mut bounds = v.area;
        bounds.min.y += top;
        bounds.max.y -= bottom;
        Self::fit(
            bounds,
            v.portrait(),
            g,
            if v.compact() {
                8. * v.touch_scale()
            } else {
                10. * v.k
            },
        )
    }
    fn fit(bounds: Rect, portrait: bool, g: &Game, margin: f32) -> Self {
        let size = vec2(g.b.w as f32, g.b.h as f32);
        let turned = portrait == (size.x > size.y);
        let space = (bounds.size() - Vec2::splat(2. * margin)).max(Vec2::splat(1.));
        let span = inverse(space, turned).abs();
        let cell = (span.x / size.x).min(span.y / size.y) * g.s.zoom;
        let center = bounds.center();
        let origin =
            center + project(Vec2::from(g.s.pan) - (size - Vec2::splat(1.)) * 0.5, turned) * cell;
        Self {
            bounds,
            cell,
            origin,
            center,
            w: g.b.w,
            turned,
        }
    }
    pub fn point(&self, j: i32) -> Pos2 {
        self.origin
            + project(vec2((j % self.w) as f32, (j / self.w) as f32), self.turned) * self.cell
    }
    fn visible(&self, g: &Game) -> [i32; 4] {
        let a = self.coords(self.bounds.min);
        let b = self.coords(self.bounds.max);
        let lo = a.min(b).floor() - Vec2::splat(1.);
        let hi = a.max(b).ceil() + Vec2::splat(1.);
        [
            (lo.x as i32).max(0),
            (lo.y as i32).max(0),
            (hi.x as i32).min(g.b.w - 1),
            (hi.y as i32).min(g.b.h - 1),
        ]
    }
    fn coords(&self, p: Pos2) -> Vec2 {
        inverse((p - self.origin) / self.cell, self.turned)
    }
    pub fn hit(&self, g: &Game, p: Pos2) -> Option<usize> {
        if !self.bounds.contains(p) {
            return None;
        }
        let u = self.coords(p);
        g.b.hit(&g.s, u.x, u.y)
    }
    pub fn adjust(&self, g: &mut Game, p: Pos2, delta: Vec2, zoom: f32) {
        if !zoom.is_finite() || zoom <= 0. || !delta.is_finite() || !p.is_finite() {
            return;
        }
        let z = (g.s.zoom * zoom).clamp(0.5, 5.);
        let ratio = z / g.s.zoom;
        // p is the current midpoint, p - delta is its previous position.
        let travel = inverse(
            (delta * ratio + (p - self.center) * (1. - ratio)) / (self.cell * ratio),
            self.turned,
        );
        let size = vec2(g.b.w as f32, g.b.h as f32);
        let span = inverse(self.bounds.size(), self.turned).abs() / (self.cell * ratio);
        let limit = (size * 0.5 + span * 0.25).min(size * 0.5 + Vec2::splat(2.));
        g.s.pan = (Vec2::from(g.s.pan) + travel).clamp(-limit, limit).into();
        g.s.zoom = z;
    }
}
fn shaft(p: &Painter, pts: &[Pos2], s: f32, c: C, width: f32, style: usize) {
    if pts.len() < 2 {
        return;
    }
    let mut line = Vec::with_capacity(pts.len() + 4);
    line.push(pts[0]);
    for v in pts.windows(3) {
        let a = v[0] - v[1];
        let b = v[2] - v[1];
        if a.x * b.y == a.y * b.x {
            continue;
        }
        let r = (0.27 * s).min(a.length() * 0.45).min(b.length() * 0.45);
        if style == 2 || r < 1.5 {
            line.push(v[1]);
            continue;
        }
        let l = a.normalized() * r;
        let h = b.normalized() * r;
        for t in [0., 0.25, 0.5, 0.75, 1.] {
            line.push(v[1] + l * (1. - t) * (1. - t) + h * t * t)
        }
    }
    line.push(*pts.last().unwrap());
    p.add(Shape::line(line, Stroke::new(width, c)));
    p.circle_filled(pts[0], width * 0.5, c);
}
pub fn arrow(
    p: &Painter,
    pts: &[Pos2],
    d: Vec2,
    s: f32,
    c: C,
    style: usize,
    v: &View,
    hot: bool,
    power: u8,
) {
    let tip = *pts.last().unwrap();
    let width = (s * [
        0.178, 0.135, 0.17, 0.14, 0.19, 0.145, 0.20, 0.13, 0.15, 0.16, 0.15, 0.15, 0.16, 0.14,
        0.18, 0.14, 0.17,
    ][style])
        .max(0.9);
    if hot {
        shaft(p, pts, s, c.gamma_multiply(0.2), s * 0.48, style)
    }
    shaft(p, pts, s, c, width, style);
    if power > 0 && s > 7. {
        p.circle_filled(pts[0], s * 0.168, c);
        p.circle_filled(
            pts[0],
            s * 0.078,
            if power == 1 { rgb(0xff5487) } else { v.bg },
        );
    }
    let point = |x, y| tip + s * (d * x + d.rot90() * y);
    let color = if c == v.ink && (10..=14).contains(&style) {
        rgb([0xfd5973, 0x28c995, 0xe3ae37, 0x4abcff, 0xb28afa][style - 10])
    } else {
        c
    };
    let triangle = |x, y, z| {
        p.add(Shape::convex_polygon(
            vec![point(x, 0.), point(y, z), point(y, -z)],
            color,
            Stroke::NONE,
        ));
    };
    match style {
        15 => {
            for x in [-0.16, 0.12] {
                p.add(Shape::convex_polygon(
                    vec![
                        point(x + 0.22, 0.),
                        point(x, 0.18),
                        point(x - 0.17, 0.),
                        point(x, -0.18),
                    ],
                    color,
                    Stroke::NONE,
                ));
            }
        }
        16 => {
            p.circle_filled(tip, s * 0.21, v.bg);
            p.circle_stroke(tip, s * 0.21, Stroke::new(width * 0.65, color));
            p.line(
                vec![point(0.12, -0.2), point(0.35, 0.), point(0.12, 0.2)],
                Stroke::new(width * 0.7, color),
            );
        }
        1 | 3 => {
            for i in 0..if style == 3 { 2 } else { 1 } {
                let x = 0.28 - i as f32 * 0.31;
                p.add(Shape::line(
                    vec![point(x - 0.31, -0.28), point(x, 0.), point(x - 0.31, 0.28)],
                    Stroke::new((s * 0.14).max(1.), color),
                ));
            }
        }
        2 => triangle(0.43, -0.14, 0.24),
        4 => {
            p.circle_filled(tip, s * 0.21, color);
            triangle(0.43, 0., 0.26)
        }
        5 => {
            triangle(0.37, -0.21, 0.32);
            triangle(0.05, -0.34, 0.18)
        }
        6 => {
            triangle(0.41, -0.06, 0.35);
            p.line_segment(
                [point(-0.21, -0.26), point(-0.21, 0.26)],
                Stroke::new(width * 0.56, color),
            );
        }
        7 => {
            triangle(0.4, -0.15, 0.3);
            p.circle_filled(tip, s * 0.082, v.bg);
        }
        8 => {
            p.add(Shape::convex_polygon(
                vec![
                    point(0.4, 0.),
                    point(0., 0.25),
                    point(-0.18, 0.25),
                    point(-0.18, -0.25),
                    point(0., -0.25),
                ],
                color,
                Stroke::NONE,
            ));
        }
        9..=14 => {
            p.add(Shape::convex_polygon(
                vec![
                    point(0.39, 0.),
                    point(-0.04, 0.31),
                    point(-0.29, 0.),
                    point(-0.04, -0.31),
                ],
                color,
                Stroke::NONE,
            ));
            if matches!(style, 11 | 14) {
                p.line_segment(
                    [point(-0.36, -0.2), point(-0.36, 0.2)],
                    Stroke::new(width * 0.7, color),
                );
            }
            if matches!(style, 12..=14) {
                p.circle_filled(tip, s * 0.09, if style == 13 { v.bg } else { C::WHITE });
            }
        }
        _ => {
            let r = 0.065 * s;
            let corners = [point(0.32, 0.), point(-0.13, 0.23), point(-0.13, -0.23)];
            p.add(Shape::convex_polygon(
                corners.to_vec(),
                color,
                Stroke::new(r * 1.65, color),
            ));
            for t in corners {
                p.circle_filled(t, r, color);
            }
        }
    }
    if v.symbols && power != 0 {
        let at = pts[0];
        p.circle_filled(at, s * 0.39, v.bg);
        v.text(at, s * 0.78, s * 0.68, c, power);
    }
}
pub fn paint(
    v: &View,
    g: &Game,
    cam: &Camera,
    style: usize,
    trail: usize,
    grid: bool,
    hover: Option<usize>,
    guide: Option<usize>,
    preview: &[usize],
) {
    let p = v.p.with_clip_rect(cam.bounds);
    let s = cam.cell;
    let picking = g.s.picks > 0;
    if picking {
        p.rect_filled(cam.bounds, 0, rgb(0x10132a));
    }
    let [x0, y0, x1, y1] = cam.visible(g);
    if grid {
        for i in x0..=x1 {
            p.line_segment(
                [cam.point(i), cam.point(i + g.b.w * (g.b.h - 1))],
                Stroke::new(1f32, v.ink.gamma_multiply(0.16)),
            );
        }
        for i in y0..=y1 {
            p.line_segment(
                [cam.point(i * g.b.w), cam.point((i + 1) * g.b.w - 1)],
                Stroke::new(1f32, v.ink.gamma_multiply(0.16)),
            );
        }
    }
    if s > 5. {
        for y in y0..=y1 {
            for x in x0..=x1 {
                let j = (y * g.b.w + x) as usize;
                let i = g.b.grid[j];
                if g.s.cells[i] == 1 || grid {
                    let at = cam.point(j as i32);
                    if cam.bounds.contains(at) {
                        p.circle_filled(at, (s * 0.052).max(1.), v.muted.gamma_multiply(0.38));
                    }
                }
            }
        }
    }
    let mut points = Vec::with_capacity(g.b.longest + 2);
    let mut moving = false;
    for (i, q) in g.b.pieces.iter().enumerate() {
        let anim = g.anim[i];
        let age = v.now - anim.at;
        let gone = g.s.cells[i] == 1;
        if gone && (v.reduced || age >= anim.duration()) {
            continue;
        }
        let [left, top, right, bottom] = q.bounds;
        if guide != Some(i)
            && (v.reduced || age >= anim.duration())
            && (right < x0 || left > x1 || bottom < y0 || top > y1)
        {
            continue;
        }
        let d = if q.d.abs() == 1 {
            vec2(q.d as f32, 0.)
        } else {
            vec2(0., q.d.signum() as f32)
        };
        let d = project(d, cam.turned);
        let head = cam.point(q.path[0]);
        let n = q.path.len() - 1;
        let hot = hover == Some(i) && !gone;
        let mut c = if g.s.cells[i] == 2 {
            v.red
        } else {
            v.power(q.power)
        };
        if hot {
            c = v.mint
        }
        if preview.contains(&i) {
            c = v.orange
        }
        if picking {
            c = if g.b.white(&g.s, i) {
                if hot {
                    v.power(4)
                } else {
                    C::WHITE
                }
            } else {
                c.gamma_multiply(0.3)
            }
        }
        let mut shift = 0.;
        if !v.reduced && age < anim.duration() {
            moving = true;
            if gone && age >= 0. {
                let f = (age / anim.duration()) as f32;
                if anim.fade {
                    c = v.power(4).gamma_multiply(1. - f)
                } else {
                    let edge = if d.x > 0. {
                        cam.bounds.right() - head.x
                    } else if d.x < 0. {
                        head.x - cam.bounds.left()
                    } else if d.y > 0. {
                        cam.bounds.bottom() - head.y
                    } else {
                        head.y - cam.bounds.top()
                    };
                    shift = (edge.max(0.) / s + n as f32 + 1.) * f * (0.84 + 0.16 * f);
                    c = if q.power == 0 {
                        v.mint
                    } else {
                        v.power(q.power)
                    };
                }
            } else if !gone && anim.block > 0 {
                let t = ((age - anim.approach()) / 0.082) as f32;
                shift = (anim.block as f32 - 0.59)
                    * if t < 0. {
                        age as f32 / anim.approach() as f32
                    } else {
                        (1. - t) * (1. - t) * (1. + 2. * t)
                    };
                c = if anim.guarded {
                    v.power(2)
                } else if t < 0. {
                    v.power(q.power)
                } else {
                    v.red
                };
                if t >= 0. {
                    p.circle_stroke(
                        head + d * s * (anim.block as f32 - 0.4),
                        s * (0.23 + t * 0.3),
                        Stroke::new(1.8f32, c.gamma_multiply(1. - t)),
                    );
                }
            }
        }
        if !gone
            && !cam
                .bounds
                .expand((n as f32 + 1. + shift) * s)
                .contains(head)
        {
            continue;
        }
        if gone && shift > 0. && trail != 0 {
            let opacity = ((anim.duration() - age) / 0.043).clamp(0., 1.) as f32;
            crate::trails::draw(
                &p,
                trail,
                v.light && !picking,
                v.quality,
                s,
                shift,
                opacity,
                |t| {
                    if t >= n as f32 {
                        return head + d * s * (t - n as f32);
                    }
                    let j = n - t as usize;
                    cam.point(q.path[j])
                        .lerp(cam.point(q.path[j - 1]), t.fract())
                },
            );
        }
        if gone && age >= 0. && age < anim.duration() {
            let t = (age / anim.duration()) as f32;
            if anim.orange_target {
                c = v.orange.lerp_to_gamma(v.mint, (t * 3.).min(1.));
            }
            let effect = if anim.orange_target {
                7
            } else if anim.fade {
                8
            } else {
                q.power
            };
            if effect != 0 {
                power_flash(v, &p, head, d, s, t, effect);
            }
        }
        points.clear();
        if shift == 0. {
            points.extend(q.corners.iter().rev().map(|&j| cam.point(j)));
        } else if shift < n as f32 {
            let k = n - shift as usize;
            points.push(
                cam.point(q.path[k])
                    .lerp(cam.point(q.path[k - 1]), shift.fract()),
            );
            for j in (0..k).rev() {
                points.push(cam.point(q.path[j]))
            }
        } else {
            points.push(head + d * s * (shift - n as f32))
        }
        if shift > 0. {
            points.push(head + d * s * shift)
        }
        arrow(&p, &points, d, s, c, style, v, hot, q.power);
        if guide == Some(i) {
            let hit = g.b.block(&g.s, i, false);
            let col = if hit.is_some() { v.red } else { v.mint };
            let end = hit.unwrap_or(g.b.w.max(g.b.h) as usize) as f32;
            let len = end * s;
            let step = (s * 0.42).max(4.);
            let start = head + d * s * 0.3;
            let to = head + d * len;
            p.line_segment(
                [start, to],
                Stroke::new((s * 0.3).max(5.), v.bg.gamma_multiply(0.88)),
            );
            for k in 0..(len / step).ceil() as i32 {
                let a = start + d * step * k as f32;
                p.line_segment(
                    [a, a + d * step * 0.55],
                    Stroke::new((s * 0.115).max(1.7), col),
                );
            }
            if hit.is_some() {
                p.circle_stroke(to, s * 0.43, Stroke::new(2f32, col));
            }
        }
    }
    let fade = (1. - (v.now - g.start) / 0.36).clamp(0., 1.) as f32;
    if fade > 0. {
        p.rect_filled(cam.bounds, 0, v.bg.gamma_multiply(fade * fade));
        moving = true;
    }
    if moving {
        v.ctx.request_repaint()
    }
}
fn power_flash(v: &View, p: &Painter, origin: Pos2, d: Vec2, cell: f32, t: f32, id: u8) {
    let unit = cell.clamp(13., 32.);
    let rgb = v.power(match id {
        7 => 1,
        8 => 4,
        _ => id,
    });
    let color = rgb.gamma_multiply((1. - t) * (1. - t) * 0.95);
    let pen = Stroke::new((unit * 0.084).max(1.35), color);
    let path = |a: Pos2, b: Pos2| {
        p.line_segment([a, b], pen);
    };
    let r = unit * (0.36 + 1.2 * t);
    match id {
        1 | 7 => {
            let radius = if id == 1 { r } else { r * 0.62 };
            p.circle_stroke(origin, radius, pen);
            if id == 1 {
                let count = v.quality.particles(6);
                for i in 0..count {
                    let ray = Vec2::angled(i as f32 * std::f32::consts::TAU / count as f32);
                    path(
                        origin + ray * (r + unit * 0.12),
                        origin + ray * (r + unit * 0.36),
                    );
                }
            }
        }
        2 => {
            let outline = [
                (0., -1.),
                (0.86, -0.62),
                (0.7, 0.4),
                (0., 1.),
                (-0.7, 0.4),
                (-0.86, -0.62),
            ]
            .map(|(x, y)| origin + vec2(x, y) * r);
            p.add(Shape::closed_line(outline.to_vec(), pen));
        }
        3 => {
            let m = origin - Vec2::Y * unit * t * 2.;
            for axis in [Vec2::X, Vec2::Y] {
                path(m - axis * r * 0.76, m + axis * r * 0.76);
            }
        }
        4 | 8 => {
            for i in 0..3 {
                let dir = Vec2::angled(t * 2. + i as f32 * std::f32::consts::TAU / 3.);
                let m = origin + dir * if id == 8 { unit * (1. - t) } else { r };
                p.circle_filled(m, unit * 0.135, color);
            }
        }
        5 => {
            for a in [Vec2::X, Vec2::Y, vec2(0.42, 0.42), vec2(0.42, -0.42)] {
                path(origin - a * r, origin + a * r);
            }
            p.circle_stroke(origin, r * 0.68, pen);
        }
        6 => {
            let side = vec2(-d.y, d.x);
            for offset in [0., 0.55] {
                let m = origin + d * unit * (3. * t + offset);
                for sign in [-1., 1.] {
                    path(m, m + (side * sign - d) * unit * 0.32);
                }
            }
        }
        _ => {}
    }
}
#[cfg(test)]
mod camera_tests {
    use super::*;
    fn area(w: f32, h: f32) -> Rect {
        Rect::from_min_size(pos2(8., 44.), vec2(w, h))
    }
    #[test]
    fn clipping_keeps_visible_segments() {
        let mut g = Game::new(0, 2000, 6, None, 0.);
        for p in &g.b.pieces {
            let length: i32 = p
                .corners
                .windows(2)
                .map(|ab| {
                    ((ab[1] % g.b.w) - (ab[0] % g.b.w)).abs()
                        + ((ab[1] / g.b.w) - (ab[0] / g.b.w)).abs()
                })
                .sum();
            assert_eq!(length as usize + 1, p.path.len());
        }
        for size in [area(390., 662.), area(920., 420.)] {
            for scale in [0.5, 1., 3., 5.] {
                for pan in [[0., 0.], [32., -12.], [-71., 29.]] {
                    g.s.zoom = scale;
                    g.s.pan = pan;
                    let c = Camera::fit(size, size.height() > size.width(), &g, 8.);
                    let [l, t, r, b] = c.visible(&g);
                    let mut count = 0;
                    for p in &g.b.pieces {
                        let [x, y, u, z] = p.bounds;
                        let draw = x <= r && u >= l && y <= b && z >= t;
                        count += draw as usize;
                        for &j in &p.path {
                            if size.contains(c.point(j)) {
                                assert!(
                                    draw && (l..=r).contains(&(j % g.b.w))
                                        && (t..=b).contains(&(j / g.b.w))
                                );
                            }
                        }
                    }
                    if scale == 5. && pan == [0., 0.] {
                        println!("5x: {count} of {}", g.b.pieces.len());
                        assert!(count < g.b.pieces.len() / 3);
                    }
                }
            }
        }
    }
    #[test]
    fn rotated_board_hit_tests() {
        for (slot, id) in [
            (0, 1),
            (0, 10),
            (0, 1723),
            (0, 2000),
            (1, 1),
            (2, 1500),
            (3, 631),
        ] {
            let g = Game::new(slot, id, if slot == 0 { tier(id) } else { 6 }, None, 0.);
            for size in [
                area(320., 410.),
                area(390., 662.),
                area(768., 804.),
                area(840., 268.),
                area(1024., 610.),
                area(1920., 920.),
            ] {
                let cam = Camera::fit(size, size.height() > size.width(), &g, 8.);
                assert_eq!(cam.turned, size.height() > size.width());
                for (i, p) in g.b.pieces.iter().enumerate() {
                    for &j in &p.path {
                        let xy = cam.point(j);
                        assert!(size.contains(xy));
                        assert_eq!(cam.hit(&g, xy), Some(i), "slot {slot} map {id} at {j}");
                    }
                    let dir = (cam.point(p.path[0]) - cam.point(p.path[1])) / cam.cell;
                    let d = if p.d.abs() == 1 {
                        vec2(p.d as f32, 0.)
                    } else {
                        vec2(0., p.d.signum() as f32)
                    };
                    assert!((dir - project(d, cam.turned)).length() < 0.001);
                }
            }
        }
    }
    #[test]
    fn simultaneous_pan_zoom_and_rotate() {
        let mut g = Game::new(0, 1, 0, None, 0.);
        g.play(0, 5.).unwrap();
        let snapshot = g.s.cells.clone();
        for size in [area(390., 650.), area(780., 300.), area(768., 850.)] {
            let cam = Camera::fit(size, size.height() > size.width(), &g, 8.);
            let origin = size.center() + vec2(33., -21.);
            let delta = vec2(-15., 17.);
            let anchor = cam.coords(origin);
            cam.adjust(&mut g, origin + delta, delta, 1.4);
            let after = Camera::fit(size, size.height() > size.width(), &g, 8.);
            assert!((after.coords(origin + delta) - anchor).length() < 0.001);
            let rotated = Camera::fit(
                area(size.height(), size.width()),
                size.width() > size.height(),
                &g,
                8.,
            );
            assert!(
                (after.coords(size.center()) - rotated.coords(rotated.center)).length() < 0.001
            );
            assert_eq!(snapshot, g.s.cells);
            assert_eq!(g.s.turns, 1);
        }
    }
}
