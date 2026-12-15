using System;
using System.Text;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Threading;

// ---------------------------------------------------------------- one passive low-level mouse hook on its own thread (never waits on the UI thread)
//  * any button press anywhere -> our open menus close when the press is outside them
//  * takeover mode: a right-click on the bare Windows desktop shows our desktop menu instead of Explorer's
//    (only that press/release pair is consumed; every other mouse event passes through untouched)
//  * takeover mode: a left press on the bare desktop is followed (move/up, never consumed) so the host can draw a rubber-band selection
//  * a passive low-level keyboard hook: only while desktop icons are selected AND the desktop itself is focused, Esc / Delete act on that selection
static class DeskMouse
{
    delegate IntPtr LLProc(int code, IntPtr wp, IntPtr lp);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, LLProc fn, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr wp, IntPtr lp);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string n);
    [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint tid, uint msg, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(PT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct MSLL { public PT pt; public uint data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint msg; public IntPtr w, l; public uint t; public PT p; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);

    static LLProc proc, kproc; static IntPtr hook, khook; static uint tid; static Dispatcher disp; static bool swallowUp;
    static bool lTrack; static int mvX, mvY, mvPending; static uint swallowKey;
    public static Action<int, int> DeskLeftDown, DeskLeftMove, DeskLeftUp;   // physical px, on the UI thread (rubber-band)
    public static Action<int> DeskKey;                                        // 1 = Esc (clear), 2 = Delete (Recycle Bin), on the UI thread
    public static volatile bool SelActive;                                    // desktop icons are selected right now
    public static volatile bool DesktopMenuOn;          // set while the takeover surface is live
    public static Action<int, int, int> ButtonDown;     // (x, y, tick) on the UI thread
    public static Action DesktopRightClick;             // on the UI thread
    public static bool Running { get { return hook != IntPtr.Zero; } }

    public static void Start(Dispatcher d)
    {
        if (disp != null) return; disp = d;
        var t = new Thread(() =>
        {
            tid = GetCurrentThreadId(); proc = Proc;
            hook = SetWindowsHookEx(14, proc, GetModuleHandle(null), 0);    // WH_MOUSE_LL
            if (hook == IntPtr.Zero) { try { Crash.Note("[mouse] hook not installed: " + Marshal.GetLastWin32Error()); } catch { } return; }
            kproc = KProc; khook = SetWindowsHookEx(13, kproc, GetModuleHandle(null), 0);    // WH_KEYBOARD_LL (passive unless a desktop selection exists)
            if (khook == IntPtr.Zero) { try { Crash.Note("[keys] hook not installed: " + Marshal.GetLastWin32Error()); } catch { } }
            MSG m; while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { }
            UnhookWindowsHookEx(hook); hook = IntPtr.Zero;
            if (khook != IntPtr.Zero) { UnhookWindowsHookEx(khook); khook = IntPtr.Zero; }
        });
        t.IsBackground = true; t.Name = "DeskPods mouse hook"; t.Priority = ThreadPriority.AboveNormal; t.Start();
        HardExit.BeforeExit(() => { Stop(); for (int i = 0; i < 75 && hook != IntPtr.Zero; i++) Thread.Sleep(20); });   // v0.12.3: unhooked before the process ends
    }
    public static void Stop() { try { if (tid != 0) PostThreadMessage(tid, 0x12, IntPtr.Zero, IntPtr.Zero); } catch { } }

    static IntPtr Proc(int code, IntPtr wp, IntPtr lp)
    {
        try
        {
            if (code >= 0)
            {
                int msg = wp.ToInt32();
                if (msg == 0x200)
                {   // move: only looked at while a left press that began on the bare desktop is held (coalesced: one pending UI update at a time)
                    if (lTrack)
                    {
                        var s = (MSLL)Marshal.PtrToStructure(lp, typeof(MSLL)); mvX = s.pt.x; mvY = s.pt.y;
                        if (Interlocked.Exchange(ref mvPending, 1) == 0) disp.BeginInvoke(new Action(FlushMove));
                    }
                }
                else if (msg == 0x201 || msg == 0x204 || msg == 0x207 || msg == 0x20B)
                {
                    var s = (MSLL)Marshal.PtrToStructure(lp, typeof(MSLL));
                    var a = ButtonDown; if (a != null) disp.BeginInvoke(a, s.pt.x, s.pt.y, Environment.TickCount);
                    if (msg == 0x201 && DesktopMenuOn && DeskLeftDown != null && IsDesktop(s.pt)) { lTrack = true; mvX = s.pt.x; mvY = s.pt.y; disp.BeginInvoke(DeskLeftDown, s.pt.x, s.pt.y); }
                    if (msg == 0x204 && DesktopMenuOn && DesktopRightClick != null && IsDesktop(s.pt)) { swallowUp = true; return (IntPtr)1; }
                }
                else if (msg == 0x202 && lTrack)
                {
                    lTrack = false; var s = (MSLL)Marshal.PtrToStructure(lp, typeof(MSLL));
                    var u = DeskLeftUp; if (u != null) disp.BeginInvoke(u, s.pt.x, s.pt.y);
                }
                else if (msg == 0x205 && swallowUp)
                {
                    swallowUp = false; var r = DesktopRightClick; if (r != null) disp.BeginInvoke(r); return (IntPtr)1;
                }
            }
        }
        catch { }
        return CallNextHookEx(hook, code, wp, lp);
    }
    static void FlushMove()
    {
        Interlocked.Exchange(ref mvPending, 0);
        var a = DeskLeftMove; if (a != null) { try { a(mvX, mvY); } catch { } }
    }
    // keyboard: never injects anything; consumes only the Esc/Delete press (and its release) it acted on
    static IntPtr KProc(int code, IntPtr wp, IntPtr lp)
    {
        try
        {
            if (code >= 0)
            {
                int msg = wp.ToInt32(); uint vk = (uint)Marshal.ReadInt32(lp);
                if ((msg == 0x101 || msg == 0x105) && swallowKey != 0 && vk == swallowKey) { swallowKey = 0; return (IntPtr)1; }
                if (SelActive && (msg == 0x100 || msg == 0x104) && (vk == 0x1B || vk == 0x2E))
                {
                    bool injected = (Marshal.ReadInt32(lp, 8) & 0x10) != 0;
                    bool alt = (GetAsyncKeyState(0x12) & 0x8000) != 0, ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;
                    int act = KeyAction((int)vk, SelActive, !injected && ForegroundIsDesktop(), alt, ctrl);
                    if (act != 0) { swallowKey = vk; var k = DeskKey; if (k != null) disp.BeginInvoke(k, act); return (IntPtr)1; }
                }
            }
        }
        catch { }
        return CallNextHookEx(khook, code, wp, lp);
    }
    // 0 = pass the key on, 1 = clear the selection (Esc), 2 = selection to the Recycle Bin (Delete, Shift+Delete too: never a permanent delete)
    public static int KeyAction(int vk, bool selActive, bool desktopFocused, bool alt, bool ctrl)
    {
        if (!selActive || !desktopFocused || alt || ctrl) return 0;
        if (vk == 0x1B) return 1;
        if (vk == 0x2E) return 2;
        return 0;
    }
    static bool ForegroundIsDesktop()
    {
        IntPtr h = GetForegroundWindow(); if (h == IntPtr.Zero) return false;
        IntPtr root = GetAncestor(h, 2); if (root == IntPtr.Zero) root = h;
        var sb = new StringBuilder(32); GetClassName(root, sb, 32); string c = sb.ToString();
        return c == "Progman" || c == "WorkerW";
    }
    // the press lands on Explorer's own desktop (wallpaper / hidden icon view), not on an app or one of our windows
    static bool IsDesktop(PT p)
    {
        IntPtr h = WindowFromPoint(p); if (h == IntPtr.Zero) return false;
        IntPtr root = GetAncestor(h, 2); if (root == IntPtr.Zero) root = h;
        var sb = new StringBuilder(32); GetClassName(root, sb, 32); string c = sb.ToString();
        return c == "Progman" || c == "WorkerW";
    }
    public static bool IsDesktopAt(int x, int y) { return IsDesktop(new PT { x = x, y = y }); }
}