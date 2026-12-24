using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

// Ultra-thin --guard path. Program.Main calls this before any WPF / module / widget type is touched,
// so the watchdog stays a small native process whose only job is: watch the host PID, restart it
// (max 3 times in 2 minutes), and restore HideIcons=0 when it gives up or the host quit cleanly.
static class ThinGuard
{
    public const string MutexName = "Local\\DeskPodsGuard";
    const string Adv = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    static Mutex held;

    public static bool IsGuardArgs(string[] a)
    {
        return a != null && a.Length >= 2 && a[0] == "--guard";
    }

    // True when this process has not loaded WPF, WinForms, GDI+ drawing, or a DeskPods module DLL.
    public static bool LooksThin()
    {
        try
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string n = "";
                try { n = asm.GetName().Name ?? ""; } catch { }
                if (n.Equals("PresentationFramework", StringComparison.OrdinalIgnoreCase)) return false;
                if (n.Equals("PresentationCore", StringComparison.OrdinalIgnoreCase)) return false;
                if (n.Equals("WindowsBase", StringComparison.OrdinalIgnoreCase)) return false;
                if (n.Equals("System.Windows.Forms", StringComparison.OrdinalIgnoreCase)) return false;
                if (n.Equals("System.Drawing", StringComparison.OrdinalIgnoreCase)) return false;
                if (n.StartsWith("DeskPods.", StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }
        catch { return false; }
    }

    public static int Run(string pidS)
    {
        Mutex gm = null;
        try
        {
            gm = Acquire(MutexName);
            if (gm == null) return 0;
            held = gm;
            int pid = int.Parse(pidS);
            var restarts = new System.Collections.Generic.List<DateTime>();
            while (true)
            {
                Process p = null;
                try { p = Process.GetProcessById(pid); } catch { }
                if (p != null) { try { p.WaitForExit(); } catch { } }
                Thread.Sleep(700);
                if (HostAlive())
                {
                    int np = HostPid();
                    if (np > 0 && np != pid) { pid = np; continue; }
                    Thread.Sleep(1500);
                    continue;
                }
                if (File.Exists(ExitMarker()))
                {
                    if (Applied()) Restore();
                    return 0;
                }
                restarts.RemoveAll(t => (DateTime.Now - t).TotalSeconds > 120);
                Note("[guard] host " + pid + " died unexpectedly (restart " + (restarts.Count + 1) + "/3 in 2 min)");
                bool hostMode = true;
                try { hostMode = HostModeOn(); } catch { }
                if (!hostMode || restarts.Count >= 3)
                {
                    Note("[guard] giving up: restoring the desktop" + (restarts.Count >= 3 ? " (crash loop)" : ""));
                    Force();
                    return 0;
                }
                restarts.Add(DateTime.Now);
                string exe = ExePath();
                try { Process.Start(new ProcessStartInfo(exe, "--host --guarded") { UseShellExecute = false }); }
                catch (Exception ex) { Note("[guard restart] " + ex.Message); Force(); return 0; }
                int found = 0;
                for (int i = 0; i < 100 && found == 0; i++) { Thread.Sleep(100); if (HostAlive()) found = HostPid(); }
                if (found == 0) { Note("[guard] restart did not come up: restoring the desktop"); Force(); return 0; }
                pid = found;
            }
        }
        catch { }
        finally { GC.KeepAlive(gm); GC.KeepAlive(held); }
        return 0;
    }

    static string Dir()
    {
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (DirWritable(baseDir)) return baseDir;
        }
        catch { }
        try
        {
            string fb = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeskPods");
            Directory.CreateDirectory(fb);
            return fb + "\\";
        }
        catch { return AppDomain.CurrentDomain.BaseDirectory; }
    }
    static bool DirWritable(string d)
    {
        try
        {
            if (string.IsNullOrEmpty(d) || !Directory.Exists(d)) return false;
            string p = Path.Combine(d, ".wprobe_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp");
            File.WriteAllText(p, "x"); File.Delete(p); return true;
        }
        catch { return false; }
    }
    static string ExePath()
    {
        try
        {
            string loc = "";
            try { loc = Process.GetCurrentProcess().MainModule.FileName; } catch { }
            if (!string.IsNullOrEmpty(loc) && File.Exists(loc)) return loc;
        }
        catch { }
        return Path.Combine(Dir(), "DeskPods.exe");
    }
    static string StateFile() { return Path.Combine(Dir(), "takeover.state"); }
    static string ExitMarker() { return Path.Combine(Dir(), "host.exit"); }
    static string PidFile() { return Path.Combine(Dir(), "host.pid"); }
    static bool Applied() { try { return File.Exists(StateFile()); } catch { return false; } }
    static int Orig() { try { var t = File.ReadAllText(StateFile()).Trim(); return t == "1" ? 1 : 0; } catch { return 0; } }
    static int HostPid() { try { return int.Parse(File.ReadAllText(PidFile()).Trim()); } catch { return 0; } }
    static bool HostAlive()
    {
        Mutex open;
        if (!Mutex.TryOpenExisting("Local\\DeskPodsHost", out open)) return false;
        open.Dispose();
        return true;
    }
    static bool HostModeOn()
    {
        try
        {
            string f = Path.Combine(Dir(), "settings.json");
            if (!File.Exists(f)) return true;
            string json = File.ReadAllText(f, Encoding.UTF8);
            int i = json.IndexOf("\"hostMode\"", StringComparison.OrdinalIgnoreCase);
            if (i < 0) return true;
            int c = json.IndexOf(':', i);
            if (c < 0) return true;
            string rest = json.Substring(c + 1).TrimStart();
            if (rest.StartsWith("false", StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }
        catch { return true; }
    }
    static void Note(string msg)
    {
        try { File.AppendAllText(Path.Combine(Dir(), "crash.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + msg + "\r\n"); } catch { }
    }

    static int HideIcons()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(Adv)) { var v = k == null ? null : k.GetValue("HideIcons"); if (v is int) return (int)v; } } catch { }
        return 0;
    }
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    static IntPtr DefView()
    {
        IntPtr prog = FindWindow("Progman", null);
        if (FindWindowEx(prog, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) return prog;
        IntPtr w = IntPtr.Zero;
        while ((w = FindWindowEx(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero)
            if (FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) return w;
        return prog;
    }
    static bool Toggle()
    {
        IntPtr dv = DefView(); if (dv == IntPtr.Zero) return false;
        PostMessage(dv, 0x111, (IntPtr)0x7402, IntPtr.Zero);
        return true;
    }
    static bool WaitFor(int want)
    {
        for (int i = 0; i < 25; i++) { if (HideIcons() == want) return true; Thread.Sleep(100); }
        return HideIcons() == want;
    }
    static bool SetReg0() { try { Registry.SetValue(@"HKEY_CURRENT_USER\" + Adv, "HideIcons", 0, RegistryValueKind.DWord); return true; } catch { return false; } }
    static bool ForceShow()
    {
        for (int a = 0; a < 3; a++)
        {
            if (HideIcons() == 0) return true;
            Toggle(); if (WaitFor(0)) return true;
        }
        SetReg0(); Toggle(); WaitFor(1); Toggle(); WaitFor(0);
        if (HideIcons() != 0) SetReg0();
        return HideIcons() == 0;
    }
    static void Restore()
    {
        try
        {
            if (!Applied()) return;
            if (Orig() == 0 && !ForceShow()) return;
            try { File.Delete(StateFile()); } catch { }
        }
        catch { }
    }
    static void Force()
    {
        try { ForceShow(); try { File.Delete(StateFile()); } catch { } } catch { }
    }
    static Mutex Acquire(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        bool created;
        var m = new Mutex(true, name, out created);
        if (created) return m;
        try { if (m.WaitOne(0)) return m; }
        catch (AbandonedMutexException) { return m; }
        catch { try { m.Dispose(); } catch { } return null; }
        try { m.Dispose(); } catch { }
        return null;
    }
}
