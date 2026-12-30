use crate::{engine::*, view::*};
use eframe::egui::*;
pub struct Camera {
    pub bounds: Rect,
    pub cell: f32,
    pub origin: Pos2,
    pub center: Pos2,
    pub w: i32,
}
impl Camera {
    pub fn new(v: &View, g: &Game) -> Self {
        let mut bounds = v.area;
        bounds.min.y += 84. * v.k;
        bounds.max.y -= 44. * v.k;
        let cell = ((bounds.width() - 26. * v.k) / g.b.w as f32)
            .min((bounds.height() - 15. * v.k) / g.b.h as f32)
            * g.s.zoom;
        let center = bounds.center();
        let origin = center
            + cell
                * vec2(
                    g.s.pan[0] - (g.b.w - 1) as f32 / 2.,
                    g.s.pan[1] - (g.b.h - 1) as f32 / 2.,
                );
        Self {
            bounds,
            cell,
            origin,
            center,
            w: g.b.w,
        }
    }
    pub fn point(&self, j: i32) -> Pos2 {
        self.origin + self.cell * vec2((j % self.w) as f32, (j / self.w) as f32)
    }
    pub fn hit(&self, g: &Game, p: Pos2) -> Option<usize> {
        if !self.bounds.contains(p) {
            return None;
        }
        let u = (p - self.origin) / self.cell;
        g.b.hit(&g.s, u.x, u.y)
    }
    pub fn adjust(&self, g: &mut Game, p: Pos2, delta: Vec2, zoom: f32) {
        let z = (g.s.zoom * zoom).clamp(0.5, 5.);
        let ratio = z / g.s.zoom;
        g.s.zoom = z;
        let travel = (delta + (p - self.center) * (1. - ratio)) / (self.cell * ratio);
        let limit = vec2(g.b.w as f32, g.b.h as f32) * 0.5
            + self.bounds.size() / (self.cell * ratio) * 0.25;
        g.s.pan = [
            (g.s.pan[0] + travel.x).clamp(-limit.x, limit.x),
            (g.s.pan[1] + travel.y).clamp(-limit.y, limit.y),
        ];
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
        0.178, 0.135, 0.17, 0.14, 0.19, 0.145, 0.20, 0.13, 0.15, 0.16, 0.15, 0.15, 0.16, 0.14, 0.18,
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
    let color = if c == v.ink && style >= 10 {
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
    if grid {
        for i in 0..g.b.w {
            p.line_segment(
                [cam.point(i), cam.point(i + g.b.w * (g.b.h - 1))],
                Stroke::new(1f32, v.ink.gamma_multiply(0.16)),
            );
        }
        for i in 0..g.b.h {
            p.line_segment(
                [cam.point(i * g.b.w), cam.point((i + 1) * g.b.w - 1)],
                Stroke::new(1f32, v.ink.gamma_multiply(0.16)),
            );
        }
    }
    if s > 5. {
        for (j, &i) in g.b.grid.iter().enumerate() {
            if g.s.cells[i] == 1 || grid {
                let at = cam.point(j as i32);
                if cam.bounds.contains(at) {
                    p.circle_filled(at, (s * 0.052).max(1.), v.muted.gamma_multiply(0.38));
                }
            }
        }
    }
    let mut moving = false;
    for (i, q) in g.b.pieces.iter().enumerate() {
        let anim = g.anim[i];
        let age = v.now - anim.at;
        let gone = g.s.cells[i] == 1;
        if gone && age >= anim.duration() {
            continue;
        }
        let d = if q.d.abs() == 1 {
            vec2(q.d as f32, 0.)
        } else {
            vec2(0., q.d.signum() as f32)
        };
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
        if age < anim.duration() {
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
            crate::trails::draw(&p, trail, v.light && !picking, s, shift, opacity, |t| {
                if t >= n as f32 {
                    return head + d * s * (t - n as f32);
                }
                let j = n - t as usize;
                cam.point(q.path[j])
                    .lerp(cam.point(q.path[j - 1]), t.fract())
            });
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
        let mut points = Vec::with_capacity(q.path.len() + 2);
        if shift < n as f32 {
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
                for i in 0..6 {
                    let ray = Vec2::angled(i as f32 * std::f32::consts::TAU / 6.);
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
