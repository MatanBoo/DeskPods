//! The motion: where the drawn cursor is, given where the real one is. No Windows code here.

use crate::shape::{ARROW, DROP, LOADER, SHAPES, TEXT, TICK};
use std::f64::consts::TAU;

#[derive(Clone, Copy, Default, Debug)]
pub struct Spring {
    pub x: f64,
    pub v: f64,
}

impl Spring {
    pub fn at(x: f64) -> Self {
        Spring { x, v: 0.0 }
    }
    /// `w` speed, `z` damping (1 = no bounce), `lead` how much of the target's own velocity is
    /// passed on, which is what makes the start feel eager instead of laggy.
    fn step(&mut self, to: f64, to_v: f64, w: f64, z: f64, lead: f64, h: f64) {
        self.v += (w * w * (to - self.x) + lead * z * w * to_v - 2.0 * z * w * self.v) * h;
        self.x += self.v * h;
    }
    pub fn to(&mut self, to: f64, w: f64, z: f64, h: f64) {
        self.step(to, 0.0, w, z, 0.0, h);
    }
    pub fn still(&self, to: f64, close: f64) -> bool {
        (self.x - to).abs() < close && self.v.abs() < close * 20.0
    }
}

/// Splits a frame into small fixed steps: stiff springs stay stable even after a stutter.
pub fn substeps(dt: f64) -> (usize, f64) {
    let dt = dt.clamp(0.001, 0.04);
    let n = (dt / 0.002).ceil();
    (n as usize, dt / n)
}

#[derive(Clone, Copy)]
pub struct Feel {
    hz: f64,
    damping: f64,
    lead: f64,
    wobble: f64,
    stretch: f64,
    /// Size while a button is held.
    press: f64,
}

/// Crisp, Smooth, Liquid: speed, damping, eagerness, wobble. These numbers are the feel; tune them here.
const FEELS: [(f64, f64, f64, f64); 3] = [(9.0, 1.0, 0.4, 0.8), (4.6, 0.78, 0.55, 0.42), (2.9, 0.52, 0.4, 0.13)];

/// Glass, Metal, Ink, Clay, high contrast: speed, damping, stretch, and how far a click squashes it.
const WEIGHT: [(f64, f64, f64, f64); 5] =
    [(1.0, 1.0, 1.0, 0.84), (0.85, 1.2, 0.4, 0.93), (1.1, 0.92, 1.5, 0.78), (0.88, 1.15, 0.8, 0.62), (1.0, 1.0, 0.8, 0.86)];

/// The fastest a spring may be: in 2 ms steps anything stiffer would shake itself apart.
const STIFFEST: f64 = 300.0;

/// `strength` is how much glide: 1 is normal, 0 follows the mouse exactly.
pub fn feel(feel: usize, material: usize, stretch: bool, strength: f64) -> Feel {
    let ((hz, damping, lead, wobble), (faster, damper, st, press)) = (FEELS[feel], WEIGHT[material]);
    // gentler than one to one, or twice the strength would feel like steering a boat
    let more = strength.powf(0.7);
    let stretch = if stretch { st * more } else { 0.0 };
    Feel { hz: hz * faster / more, damping: damping * damper, lead, wobble: wobble * damper, stretch, press }
}

const SNAP_SECS: f64 = 0.14;
const DROPLET_SECS: f64 = 0.085;

pub struct Input {
    pub x: f64,
    pub y: f64,
    /// A button went down since the last frame.
    pub clicked: bool,
    pub held: bool,
    pub shape: usize,
    /// Pixels per design pixel, so the feel is the same on every screen.
    pub scale: f64,
    /// Windows' "animation effects" setting is off: follow exactly.
    pub calm: bool,
    /// Chosen cursor size, 1 = normal.
    pub size: f64,
    /// Over something dark.
    pub dark: bool,
}

pub struct Glide {
    pub x: Spring,
    pub y: Spring,
    /// Stretch as a springy ellipse. Low damping makes it ring like a drop.
    pub stretch: [Spring; 2],
    pub lean: Spring,
    pub press: Spring,
    pub size: Spring,
    /// 0 over light things, 1 over dark ones.
    pub tone: Spring,
    pub blend: [Spring; SHAPES],
    /// The real mouse's speed in design pixels a second, fading out after it stops.
    pub speed: f64,
    target: (f64, f64),
    target_v: (f64, f64),
    /// Where press, size and tone are heading.
    targets: [f64; 3],
    snap: f64,
    droplet: f64,
    shown: usize,
}

impl Glide {
    pub fn new(x: f64, y: f64) -> Self {
        let mut blend = [Spring::default(); SHAPES];
        blend[ARROW].x = 1.0;
        Glide {
            x: Spring::at(x),
            y: Spring::at(y),
            stretch: Default::default(),
            lean: Spring::default(),
            press: Spring::at(1.0),
            size: Spring::at(1.0),
            tone: Spring::default(),
            blend,
            speed: 0.0,
            target: (x, y),
            target_v: (0.0, 0.0),
            targets: [1.0, 1.0, 0.0],
            snap: 0.0,
            droplet: 0.0,
            shown: ARROW,
        }
    }

    pub fn step(&mut self, i: &Input, feel: &Feel, dt: f64) {
        let dt = dt.clamp(0.001, 0.04);
        let raw = ((i.x - self.target.0) / dt, (i.y - self.target.1) / dt);
        let k = 1.0 - (-dt * 45.0).exp();
        self.target_v.0 += (raw.0 - self.target_v.0) * k;
        self.target_v.1 += (raw.1 - self.target_v.1) * k;
        self.target = (i.x, i.y);
        self.speed = (raw.0.hypot(raw.1) / i.scale).max(self.speed * (-dt * 14.0).exp());
        self.targets = [if i.held { feel.press } else { 1.0 }, i.size, i.dark as u8 as f64];

        self.snap = if i.clicked { SNAP_SECS } else { self.snap - dt };
        if i.shape != self.shown {
            self.shown = i.shape;
            self.droplet = if i.calm { 0.0 } else { DROPLET_SECS };
        }
        self.droplet -= dt;
        let shape = if self.droplet > 0.0 { DROP } else { self.shown };

        // looser when fast, tighter when slow, near-instant on click
        let (w, z, lead) = if self.snap > 0.0 {
            (165.0, 1.0, 1.0)
        } else {
            let tight = 1.0 + 0.7 * (1.0 - (self.speed / 700.0).min(1.0));
            ((TAU * feel.hz * tight).min(STIFFEST), feel.damping, feel.lead)
        };
        let v = self.x.v.hypot(self.y.v) / i.scale;
        let moves = !i.calm && shape != LOADER && shape != TICK;
        let amount = if moves { (v / 5000.0).min(0.34) * feel.stretch } else { 0.0 };
        let axis = 2.0 * self.y.v.atan2(self.x.v);
        let lean = (self.x.v / i.scale / 85.0).clamp(-18.0, 18.0) * feel.stretch.min(1.0);
        let lean = if moves && shape < TEXT { lean } else { 0.0 };

        let (n, h) = substeps(dt);
        for _ in 0..n {
            if i.calm || feel.hz.is_infinite() {
                (self.x, self.y) = (Spring::at(i.x), Spring::at(i.y));
            } else {
                self.x.step(i.x, self.target_v.0, w, z, lead, h);
                self.y.step(i.y, self.target_v.1, w, z, lead, h);
            }
            if i.calm {
                self.size = Spring::at(i.size);
            } else {
                self.size.to(i.size, 17.0, 0.62, h);
            }
            self.stretch[0].to(amount * axis.cos(), 27.0, feel.wobble, h);
            self.stretch[1].to(amount * axis.sin(), 27.0, feel.wobble, h);
            self.lean.to(lean, 20.0, 0.6, h);
            self.press.to(self.targets[0], 38.0, 0.45, h);
            self.tone.to(self.targets[2], 16.0, 1.0, h);
            for (n, b) in self.blend.iter_mut().enumerate() {
                b.to((n == shape) as u8 as f64, 40.0, 0.86, h);
            }
        }
    }

    /// A turn of the wheel pulls the cursor tall for a moment, like a drop being tugged.
    pub fn scrolled(&mut self, feel: &Feel) {
        self.stretch[0].v = (self.stretch[0].v - 2.6 * feel.stretch).max(-5.0);
    }

    /// Nothing visible would change next frame, so the app can sleep.
    pub fn at_rest(&self) -> bool {
        self.shown != LOADER
            && self.droplet <= 0.0
            && self.snap <= 0.0
            && self.x.still(self.target.0, 0.05)
            && self.y.still(self.target.1, 0.05)
            && self.stretch.iter().all(|s| s.still(0.0, 0.002))
            && self.lean.still(0.0, 0.1)
            && self.press.still(self.targets[0], 0.003)
            && self.size.still(self.targets[1], 0.002)
            && self.tone.still(self.targets[2], 0.01)
            && self.blend.iter().enumerate().all(|(n, b)| b.still((n == self.shown) as u8 as f64, 0.004))
    }
}

/// A slow, tiny swell while the mouse rests, given for how many seconds it has. It ends by itself after a
/// minute, so that an unattended computer is left in peace.
pub fn breath(still: f64) -> f64 {
    const EACH: f64 = 4.0;
    let t = still - 2.0;
    if (0.0..EACH * 15.0).contains(&t) { 0.02 * (1.0 - (t / EACH * TAU).cos()) } else { 0.0 }
}

/// Notices the mouse being shaken: several fast changes of direction in a short time.
#[derive(Default)]
pub struct Shake {
    x: f64,
    way: f64,
    turns: Vec<f64>,
    until: f64,
}

impl Shake {
    /// `now` in seconds, `speed` in design pixels a second. True while the cursor should be big.
    pub fn step(&mut self, x: f64, speed: f64, now: f64) -> bool {
        let d = x - self.x;
        if d.abs() > 6.0 {
            if speed > 900.0 && d.signum() != self.way {
                self.way = d.signum();
                self.turns.push(now);
            }
            self.x = x;
        }
        self.turns.retain(|t| now - t < 0.6);
        if self.turns.len() > 5 {
            self.until = now + 0.7;
        }
        now < self.until
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn input(x: f64) -> Input {
        Input { x, y: 0.0, clicked: false, held: false, shape: ARROW, scale: 1.0, calm: false, size: 1.0, dark: false }
    }

    /// A 400 px flick over 180 ms, then rest. Returns the furthest point reached.
    fn flick(feel: &Feel, dt: f64) -> (Glide, f64) {
        let (mut g, mut t, mut far) = (Glide::new(0.0, 0.0), 0.0f64, 0.0f64);
        while t < 2.5 {
            let u = (t / 0.18).min(1.0);
            g.step(&input(400.0 * u * u * (3.0 - 2.0 * u)), feel, dt);
            far = far.max(g.x.x);
            t += dt;
        }
        (g, far - 400.0)
    }

    #[test]
    fn every_feel_and_material_lands_on_the_real_cursor_and_sleeps() {
        for f in 0..3 {
            for m in 0..5 {
                for hz in [30.0, 60.0, 144.0, 360.0] {
                    let (g, _) = flick(&feel(f, m, true, 1.0), 1.0 / hz);
                    assert!((g.x.x - 400.0).abs() < 0.05, "feel {f} material {m} at {hz} Hz: {}", g.x.x);
                    assert!(g.at_rest(), "feel {f} material {m} still moving at {hz} Hz");
                }
            }
        }
    }

    #[test]
    fn feels_are_clearly_different() {
        let over = [0, 1, 2].map(|f| flick(&feel(f, 0, true, 1.0), 1.0 / 144.0).1);
        assert!(over[0] < 1.5 && over[1] < 10.0 && over[2] > 12.0, "{over:?}");
    }

    #[test]
    fn strength_goes_from_nothing_to_a_lot() {
        let far = |s: f64| {
            let mut g = Glide::new(0.0, 0.0);
            (0..12).for_each(|n| g.step(&input(n as f64 * 40.0), &feel(1, 0, true, s), 1.0 / 144.0));
            440.0 - g.x.x
        };
        assert_eq!(far(0.0), 0.0);
        assert!(far(0.25) < far(1.0) * 0.6 && far(2.0) > far(1.0) * 1.2, "{} {} {}", far(0.25), far(1.0), far(2.0));
        for (f, m, s) in (0..240).map(|n| (n % 3, n / 3 % 4, (n / 12 + 1) as f64 * 0.1)) {
            for hz in [30.0, 144.0] {
                let (g, over) = flick(&feel(f, m, true, s), 1.0 / hz);
                assert!((g.x.x - 400.0).abs() < 1.0 && over < 200.0, "feel {f} material {m} strength {s} at {hz} Hz: {} {over}", g.x.x);
            }
        }
    }

    #[test]
    fn breathing_starts_and_ends_softly() {
        assert_eq!((breath(1.0), breath(2.0), breath(62.0), breath(1e6)), (0.0, 0.0, 0.0, 0.0));
        assert!((breath(4.0) - 0.04).abs() < 1e-9 && breath(61.99) < 0.001);
    }

    #[test]
    fn click_pulls_the_cursor_onto_the_target() {
        for hz in [30.0f64, 60.0, 144.0] {
            let mut g = Glide::new(0.0, 0.0);
            let mut i = input(60.0);
            (i.clicked, i.held) = (true, true);
            for _ in 0..(0.06 * hz).ceil() as usize {
                g.step(&i, &feel(2, 0, true, 1.0), 1.0 / hz);
                i.clicked = false;
            }
            assert!((g.x.x - 60.0).abs() < 3.0, "{} at {hz} Hz", g.x.x);
        }
    }

    #[test]
    fn resizing_settles_on_the_chosen_size() {
        let mut g = Glide::new(0.0, 0.0);
        let mut i = input(0.0);
        for size in [3.0, 0.5, 1.0] {
            i.size = size;
            for _ in 0..200 {
                g.step(&i, &feel(1, 0, true, 1.0), 0.007);
            }
            assert!((g.size.x - size).abs() < 0.002 && g.at_rest());
        }
    }

    #[test]
    fn calm_follows_exactly() {
        let mut g = Glide::new(0.0, 0.0);
        let mut i = input(500.0);
        i.calm = true;
        g.step(&i, &feel(2, 0, true, 1.0), 0.016);
        assert_eq!(g.x.x, 500.0);
    }

    #[test]
    fn only_a_real_shake_grows_the_cursor() {
        let run = |path: fn(f64) -> f64| {
            let (mut s, mut last, mut grew) = (Shake::default(), 0.0, false);
            for n in 0..144 {
                let t = n as f64 / 144.0;
                let x = path(t);
                grew |= s.step(x, (x - last).abs() * 144.0, t);
                last = x;
            }
            grew
        };
        assert!(run(|t| 150.0 * (t * 50.0).sin()), "a shake was missed");
        assert!(!run(|t| 1500.0 * t), "a fast straight move counted");
        assert!(!run(|t| 60.0 * (t * 12.0).sin()), "slow back and forth counted");
    }
}
