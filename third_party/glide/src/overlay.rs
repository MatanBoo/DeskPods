//! Click-through windows to draw in, and a look at the screen behind them for the glass to bend.

use crate::shape::Behind;
use std::ptr::{null, null_mut};
use std::sync::atomic::{AtomicBool, AtomicU32, Ordering::Relaxed};
use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};
use tiny_skia::{Color, PixmapMut};
use windows_sys::Win32::Foundation::*;
use windows_sys::Win32::Graphics::Gdi::*;
use windows_sys::Win32::System::Threading::*;
use windows_sys::Win32::UI::Magnification::*;
use windows_sys::Win32::UI::WindowsAndMessaging::*;
use windows_sys::core::w;

pub fn to_bgra(data: &mut [u8]) {
    data.as_chunks_mut::<4>().0.iter_mut().for_each(|p| p.swap(0, 2));
}

pub unsafe fn dib(w: i32, h: i32) -> (HBITMAP, *mut u8) {
    unsafe {
        let mut info: BITMAPINFO = std::mem::zeroed();
        let size = size_of::<BITMAPINFOHEADER>() as u32;
        info.bmiHeader = BITMAPINFOHEADER { biSize: size, biWidth: w, biHeight: -h, biPlanes: 1, biBitCount: 32, ..std::mem::zeroed() };
        let mut bits = null_mut();
        let bitmap = CreateDIBSection(null_mut(), &info, DIB_RGB_COLORS, &mut bits, null_mut(), 0);
        (bitmap, bits as *mut u8)
    }
}

/// A picture in memory that Windows can also draw into. Only ever grows, in steps.
struct Canvas {
    dc: HDC,
    bitmap: HBITMAP,
    bits: *mut u8,
    w: i32,
    h: i32,
}

impl Canvas {
    unsafe fn new() -> Self {
        Canvas { dc: unsafe { CreateCompatibleDC(null_mut()) }, bitmap: null_mut(), bits: null_mut(), w: 0, h: 0 }
    }

    unsafe fn fit(&mut self, w: i32, h: i32) -> bool {
        if w <= self.w && h <= self.h && w * h * 6 > self.w * self.h {
            return true;
        }
        let up = |n: i32| (n + 63) / 64 * 64;
        let (w, h) = (up(w), up(h));
        unsafe {
            let (bitmap, bits) = dib(w, h);
            if bitmap.is_null() {
                return false;
            }
            SelectObject(self.dc, bitmap);
            if !self.bitmap.is_null() {
                DeleteObject(self.bitmap);
            }
            (self.bitmap, self.bits, self.w, self.h) = (bitmap, bits, w, h);
        }
        true
    }
}

/// A click-through window that Windows blends over everything else.
pub struct Overlay {
    pub hwnd: HWND,
    canvas: Canvas,
    pub visible: bool,
    /// 0 to 255.
    pub opacity: u8,
}

impl Overlay {
    pub unsafe fn new(class: *const u16, title: *const u16, instance: HINSTANCE) -> Self {
        let style = WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
        unsafe {
            let hwnd = CreateWindowExW(style, class, title, WS_POPUP, 0, 0, 1, 1, null_mut(), null_mut(), instance, null());
            Overlay { hwnd, canvas: Canvas::new(), visible: false, opacity: 255 }
        }
    }

    /// Lets `draw` fill a clear picture `w` by `h`, then shows it with its corner at `x`, `y`.
    pub unsafe fn paint(&mut self, x: i32, y: i32, w: i32, h: i32, draw: impl FnOnce(&mut PixmapMut)) {
        unsafe {
            if w < 1 || h < 1 || !self.canvas.fit(w, h) {
                return;
            }
            GdiFlush();
            let wide = self.canvas.w;
            let data = std::slice::from_raw_parts_mut(self.canvas.bits, (wide * h * 4) as usize);
            let Some(mut pic) = PixmapMut::from_bytes(data, wide as u32, h as u32) else { return };
            pic.fill(Color::TRANSPARENT);
            draw(&mut pic);
            to_bgra(data);
            let (op, alpha) = (AC_SRC_OVER as u8, AC_SRC_ALPHA as u8);
            let blend = BLENDFUNCTION { BlendOp: op, BlendFlags: 0, SourceConstantAlpha: self.opacity, AlphaFormat: alpha };
            let (at, size, zero) = (POINT { x, y }, SIZE { cx: w, cy: h }, POINT { x: 0, y: 0 });
            UpdateLayeredWindow(self.hwnd, null_mut(), &at, &size, self.canvas.dc, &zero, 0, &blend, ULW_ALPHA);
            if !self.visible {
                ShowWindow(self.hwnd, SW_SHOWNOACTIVATE);
                self.visible = true;
            }
        }
    }

    pub unsafe fn hide(&mut self) {
        if self.visible {
            unsafe { ShowWindow(self.hwnd, SW_HIDE) };
            self.visible = false;
        }
    }

    /// Other apps keep raising themselves, so this has to be repeated.
    pub unsafe fn stay_on_top(&self) {
        if self.visible {
            unsafe { SetWindowPos(self.hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE) };
        }
    }

    /// Keeps this window out of everything that reads the screen: us, screenshots and recordings.
    pub unsafe fn leave_out_of_captures(&self, out: bool) -> bool {
        unsafe { SetWindowDisplayAffinity(self.hwnd, if out { WDA_EXCLUDEFROMCAPTURE } else { WDA_NONE }) != 0 }
    }
}

#[derive(Clone, Copy, Default)]
struct Want {
    on: bool,
    moving: bool,
    area: (i32, i32, i32, i32),
}

struct Shared {
    want: Mutex<Want>,
    /// A Windows event, so that the thread can wait for this and for window messages at once.
    asked: usize,
    shot: Mutex<Arc<Behind>>,
    /// The picture is without our own windows, although recorders can see them.
    clean: AtomicBool,
    /// Goes up whenever the picture is a different one.
    serial: AtomicU32,
}

/// Reads the screen around the cursor. A read takes about 10 ms, so it runs beside the animation.
/// Nothing is stored or sent anywhere: each picture replaces the last one in memory.
pub struct Eye(Arc<Shared>);

impl Eye {
    /// `ours` are the windows to look through. The last one is told when something changes under a still cursor.
    pub fn new(ours: [HWND; 4]) -> Self {
        let asked = unsafe { CreateEventW(null(), 0, 0, null()) } as usize;
        let shared = Arc::new(Shared {
            want: Default::default(),
            asked,
            shot: Default::default(),
            clean: AtomicBool::new(false),
            serial: AtomicU32::new(0),
        });
        // window handles may be used from any thread, but only numbers may travel there
        let (theirs, ours) = (shared.clone(), ours.map(|w| w as usize));
        let (ready, started) = std::sync::mpsc::channel();
        std::thread::spawn(move || unsafe {
            let ours = ours.map(|w| w as HWND);
            MagInitialize();
            let lens = Vec::from_iter(magnifier(ours, 256));
            _ = ready.send(());
            watch(&theirs, ours, lens)
        });
        // the magnifier only gives pictures to the first thread that starts it, so nobody may go before
        _ = started.recv();
        Eye(shared)
    }

    pub fn look(&self, x: i32, y: i32, w: i32, h: i32, moving: bool) {
        let was = std::mem::replace(&mut *self.0.want.lock().unwrap(), Want { on: true, moving, area: (x, y, w, h) });
        if moving && !was.moving || !was.on {
            unsafe { SetEvent(self.0.asked as HANDLE) };
        }
    }

    pub fn clean(&self) -> bool {
        self.0.clean.load(Relaxed)
    }

    pub fn close(&self) {
        self.0.want.lock().unwrap().on = false;
    }

    pub fn latest(&self) -> Arc<Behind> {
        self.0.shot.lock().unwrap().clone()
    }

    pub fn serial(&self) -> u32 {
        self.0.serial.load(Relaxed)
    }
}

/// The widest area the magnifier can read: Windows' magnifier copies past the end of its picture of the
/// screen, and crashes us, when its block is larger than the main screen (2048 on a 1920 by 1080 one did).
pub fn most() -> i32 {
    let m = |i| unsafe { GetSystemMetrics(i) };
    m(SM_CXSCREEN).min(m(SM_CYSCREEN)) / 256 * 256
}

/// Cuts a span from `lo` to `hi` that is longer than `most` down to `most`, around `mid` where it can.
pub fn fit((lo, hi): (i32, i32), mid: i32, most: i32) -> (i32, i32) {
    if hi - lo <= most {
        return (lo, hi);
    }
    let lo = (mid - most / 2).clamp(lo, hi - most);
    (lo, lo + most)
}

/// What the magnifier saw last. It hands over its pictures through a function without any context.
static SEEN: Mutex<Option<Behind>> = Mutex::new(None);
/// The piece to keep of it: x, y, width, height. The rest is never copied.
static PIECE: Mutex<[usize; 4]> = Mutex::new([0; 4]);

#[rustfmt::skip]
unsafe extern "system" fn seen(
    _: HWND, from: *mut core::ffi::c_void, head: MAGIMAGEHEADER, _: *mut core::ffi::c_void, _: MAGIMAGEHEADER, _: RECT, _: RECT, _: HRGN,
) -> i32 {
    let (w, h, wide) = (head.width as usize, head.height as usize, head.stride as usize);
    let [x, y, pw, ph] = *PIECE.lock().unwrap();
    if !from.is_null() && x + pw <= w && y + ph <= h && wide >= w * 4 && head.offset as usize + wide * h <= head.cbSize {
        // SAFETY: the header says how large the picture is, and that was just checked
        let bytes = unsafe { std::slice::from_raw_parts((from as *const u8).add(head.offset as usize), wide * h) };
        let row = |r: &[u8]| r[x * 4..(x + pw) * 4].as_chunks::<4>().0.iter().map(|p| u32::from_le_bytes(*p) & 0xFFFFFF).collect::<Vec<_>>();
        let px = bytes.chunks(wide).skip(y).take(ph).flat_map(row).collect();
        *SEEN.lock().unwrap() = Some(Behind { x: 0, y: 0, w: pw as i32, h: ph as i32, px });
    }
    1
}

/// Windows' magnifier control, never shown. It is the only way to read the screen without our own
/// windows while screenshots and recordings still see them.
/// ponytail: its picture callback is marked as old by Microsoft. If it ever goes away we are back to
/// hiding from recordings while the glass bends; Windows.Graphics.Capture would be the next thing to try.
struct Lens {
    hwnd: HWND,
    side: i32,
}

unsafe fn magnifier(mut ours: [HWND; 4], side: i32) -> Option<Lens> {
    unsafe {
        let style = WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
        let host = CreateWindowExW(style, w!("Static"), null(), WS_POPUP, 0, 0, side, side, null_mut(), null_mut(), null_mut(), null());
        SetLayeredWindowAttributes(host, 0, 255, LWA_ALPHA);
        let lens =
            CreateWindowExW(0, w!("Magnifier"), null(), WS_CHILD | WS_VISIBLE, 0, 0, side, side, host, null_mut(), null_mut(), null());
        let ready = !lens.is_null()
            && MagSetImageScalingCallback(lens, Some(seen)) != 0
            && MagSetWindowFilterList(lens, MW_FILTERMODE_EXCLUDE, ours.len() as i32, ours.as_mut_ptr()) != 0;
        if !ready {
            DestroyWindow(host); // takes the lens with it
        }
        ready.then_some(Lens { hwnd: lens, side })
    }
}

/// Pumps window messages for up to `pause` milliseconds, or until the event is set.
unsafe fn rest(asked: HANDLE, pause: u32) {
    unsafe {
        MsgWaitForMultipleObjects(1, &asked, 0, pause, QS_ALLINPUT);
        let mut msg: MSG = std::mem::zeroed();
        while PeekMessageW(&mut msg, null_mut(), 0, 0, PM_REMOVE) != 0 {
            DispatchMessageW(&msg);
        }
    }
}

unsafe fn watch(s: &Shared, ours: [HWND; 4], mut lenses: Vec<Lens>) {
    unsafe {
        let mut canvas = Canvas::new();
        let mut last = Arc::new(Behind::default());
        let mut retry = Instant::now();
        let mut trusted = false;
        loop {
            let want = *s.want.lock().unwrap();
            if !want.on {
                rest(s.asked as HANDLE, INFINITE);
                continue;
            }
            let Some(area) = on_desktop(want.area) else {
                rest(s.asked as HANDLE, 120);
                continue;
            };
            let clear = if Instant::now() >= retry { look_through(&mut lenses, ours, area) } else { None };
            let clear = clear.filter(|shot| believable(shot, &mut trusted));
            if clear.is_none() && Instant::now() >= retry {
                retry = Instant::now() + Duration::from_secs(3);
            }
            s.clean.store(clear.is_some(), Relaxed);
            let shot = clear.unwrap_or_else(|| grab(&mut canvas, area));
            let same = (shot.x, shot.y, shot.w, shot.h) == (last.x, last.y, last.w, last.h) && shot.px == last.px;
            if !same {
                last = Arc::new(shot);
                *s.shot.lock().unwrap() = last.clone();
                s.serial.fetch_add(1, Relaxed);
                if !want.moving {
                    PostMessageW(ours[3], WM_NULL, 0, 0); // something changed under a still cursor
                }
            }
            // at rest, look now and then, and more often while something moves behind the glass
            let pause = if want.moving {
                4
            } else if same {
                120
            } else {
                33
            };
            rest(s.asked as HANDLE, pause);
        }
    }
}

/// Stays on the desktop: outside it there is only black.
unsafe fn on_desktop((x, y, w, h): (i32, i32, i32, i32)) -> Option<(i32, i32, i32, i32)> {
    let m = |i| unsafe { GetSystemMetrics(i) };
    let (left, top) = (m(SM_XVIRTUALSCREEN), m(SM_YVIRTUALSCREEN));
    let (right, bottom) = (left + m(SM_CXVIRTUALSCREEN), top + m(SM_CYVIRTUALSCREEN));
    let (x1, y1) = ((x + w).min(right), (y + h).min(bottom));
    let (x, y) = (x.max(left), y.max(top));
    (x1 - x > 1 && y1 - y > 1).then_some((x, y, x1 - x, y1 - y))
}

/// Some graphics drivers only ever give the magnifier black pictures. So black means nothing until
/// it has shown something else once; after that it is a black screen.
fn believable(shot: &Behind, trusted: &mut bool) -> bool {
    *trusted = *trusted || shot.px.iter().any(|p| p & 0xF8F8F8 != 0);
    *trusted
}

/// Always reads a block as large as the lens and cuts the wanted piece out of it: Windows crashes when
/// a magnifier is resized while it works, so there is one for each size that was ever needed.
unsafe fn look_through(lenses: &mut Vec<Lens>, mut ours: [HWND; 4], (x, y, w, h): (i32, i32, i32, i32)) -> Option<Behind> {
    let m = |i| unsafe { GetSystemMetrics(i) };
    let (left, top, wide, tall) = (m(SM_XVIRTUALSCREEN), m(SM_YVIRTUALSCREEN), m(SM_CXVIRTUALSCREEN), m(SM_CYVIRTUALSCREEN));
    unsafe {
        let side = (w.max(h) + 255) / 256 * 256;
        // the app asks for no more than this, so it is only a guard
        if side > most() {
            return None;
        }
        if !lenses.iter().any(|l| l.side == side) {
            lenses.push(magnifier(ours, side)?);
        }
        let lens = lenses.iter().find(|l| l.side == side)?;
        // slide the block so that it stays on the desktop
        let (bx, by) = (x.min(left + wide - side).max(left), y.min(top + tall - side).max(top));
        *PIECE.lock().unwrap() = [x - bx, y - by, w, h].map(|v| v as usize);
        *SEEN.lock().unwrap() = None;
        // hiding the normal cursor makes Windows forget this list, so say it every time
        MagSetWindowFilterList(lens.hwnd, MW_FILTERMODE_EXCLUDE, ours.len() as i32, ours.as_mut_ptr());
        MagSetWindowSource(lens.hwnd, RECT { left: bx, top: by, right: bx + side, bottom: by + side });
        let shot = SEEN.lock().unwrap().take()?;
        Some(Behind { x, y, ..shot })
    }
}

unsafe fn grab(canvas: &mut Canvas, (x, y, w, h): (i32, i32, i32, i32)) -> Behind {
    unsafe {
        if !canvas.fit(w, h) {
            return Behind::default();
        }
        let screen = GetDC(null_mut());
        let ok = BitBlt(canvas.dc, 0, 0, w, h, screen, x, y, SRCCOPY) != 0;
        ReleaseDC(null_mut(), screen);
        GdiFlush();
        if !ok {
            return Behind::default();
        }
        let all = std::slice::from_raw_parts(canvas.bits as *const u32, (canvas.w * h) as usize);
        let px = all.chunks(canvas.w as usize).flat_map(|row| &row[..w as usize]).map(|p| p & 0xFFFFFF).collect();
        Behind { x, y, w, h, px }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use windows_sys::Win32::UI::HiDpi::*;

    /// Needs a real screen: `cargo test --release -- --ignored recordings`. Shows a red square for a moment.
    /// One test for everything, because Windows gives magnifier pictures to one thread per program.
    #[test]
    #[ignore]
    fn recordings_see_us_but_the_glass_does_not() {
        unsafe {
            // like the app, or Windows shows a scaled screen and the sizes below mean something else
            SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
            let mut ours = [0; 4].map(|_| Overlay::new(w!("Static"), null(), null_mut()));
            let eye = Eye::new([ours[0].hwnd, ours[1].hwnd, ours[2].hwnd, ours[3].hwnd]);
            assert_ne!(MagInitialize(), 0); // like the app: after the eye, never before
            looking_around_wildly_is_safe(&eye);
            wider_than_the_screen_is_safe(&eye);
            assert_ne!(MagShowSystemCursor(0), 0);
            assert_ne!(MagShowSystemCursor(1), 0);
            let (x, y, n) = (300, 300, 200);
            ours[2].paint(x, y, n, n, |p| p.fill(Color::from_rgba8(255, 0, 0, 255)));
            std::thread::sleep(Duration::from_millis(200));
            let red = |b: &Behind| b.px.iter().filter(|p| **p == 0xFF0000).count();
            let start = Instant::now();
            while start.elapsed() < Duration::from_secs(2) {
                eye.look(x - 50, y - 50, n + 100, n + 100, true);
                std::thread::sleep(Duration::from_millis(5));
            }
            let glass = eye.latest();
            let recorder = grab(&mut Canvas::new(), (x, y, n, n));
            println!("glass sees {} red pixels of {}, a recorder {}", red(&glass), glass.px.len(), red(&recorder));
            assert!(eye.clean());
            assert_eq!((glass.w, glass.h), (n + 100, n + 100));
            assert!(red(&glass) < 400);
            // the piece cut out has to be the right one: compare what is above the square
            let above = grab(&mut Canvas::new(), (x - 50, y - 50, n + 100, 40));
            let same = glass.px.iter().zip(&above.px).filter(|(a, b)| a == b).count();
            println!("{same} of {} pixels above it match", above.px.len());
            assert!(same * 10 > above.px.len() * 9);
            assert_eq!(red(&recorder), (n * n) as usize);
        }
    }

    /// A fast mouse across two screens asks for an area wider than the main screen, which once crashed
    /// Windows' magnifier.
    fn wider_than_the_screen_is_safe(eye: &Eye) {
        let (left, wide) = unsafe { (GetSystemMetrics(SM_XVIRTUALSCREEN), GetSystemMetrics(SM_CXVIRTUALSCREEN)) };
        let widths = (1000..wide).step_by(200);
        let too_wide = widths.clone().any(|w| (w + 255) / 256 * 256 > most());
        for w in widths {
            eye.look(left, 100, w, 200, true);
            // each one has to be read before the next, or the dangerous sizes could be skipped
            let start = Instant::now();
            while eye.latest().w != w && start.elapsed() < Duration::from_secs(2) {
                std::thread::sleep(Duration::from_millis(5));
            }
            assert_eq!(eye.latest().w, w);
        }
        if too_wide {
            assert!(!eye.clean(), "areas the magnifier cannot take are read the slower way");
        }
        // back to a normal area, which the magnifier takes again after its pause
        eye.look(left + 100, 100, 200, 200, true);
        let start = Instant::now();
        while !eye.clean() && start.elapsed() < Duration::from_secs(5) {
            std::thread::sleep(Duration::from_millis(10));
        }
        assert!(eye.clean());
    }

    #[test]
    fn black_is_not_believed_until_something_else_was_seen() {
        let shot = |px: [u32; 2]| Behind { x: 0, y: 0, w: 2, h: 1, px: px.to_vec() };
        let mut trusted = false;
        assert!(!believable(&shot([0, 0x020202]), &mut trusted));
        assert!(believable(&shot([0, 0x000040]), &mut trusted));
        assert!(believable(&shot([0, 0]), &mut trusted), "now it is a black screen");
    }

    #[test]
    fn long_areas_are_cut_around_the_cursor() {
        assert_eq!(fit((0, 500), 100, 1000), (0, 500));
        assert_eq!(fit((0, 3000), 1500, 1000), (1000, 2000));
        assert_eq!(fit((0, 3000), 2900, 1000), (2000, 3000));
        assert_eq!(fit((0, 3000), 10, 1000), (0, 1000));
    }

    /// A fast mouse makes the area jump and change size all the time, which once crashed Windows' magnifier.
    fn looking_around_wildly_is_safe(eye: &Eye) {
        let (mut n, mut missed, start) = (7u32, 0, Instant::now());
        while start.elapsed() < Duration::from_secs(20) {
            n = n.wrapping_mul(1664525).wrapping_add(1013904223);
            let r = |shift: u32, most: i32| (n >> shift & 0xFFF) as i32 * most / 4096;
            eye.look(r(4, 2100) - 100, r(12, 1200) - 80, 60 + r(8, 900), 60 + r(16, 900), true);
            std::thread::sleep(Duration::from_millis(7));
            missed += (start.elapsed().as_secs() > 0 && !eye.clean()) as u32;
        }
        assert_eq!(missed, 0);
    }
}
