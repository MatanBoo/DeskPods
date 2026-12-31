using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

// Optional liquid-glass cursor. DeskPods starts and stops the Glide.exe it launched.
// Glide's own auto-update stays off, and DeskPods never writes Glide's HKCU Run value.
static class GlideHost
{
    public const uint ReloadMsg = 0x8000 + 2;   // WM_APP + 2, same as Glide's settings window
    public const string WindowClass = "GlideCursor";
    public static bool SkipProcessForTest;
    public static string SettingsDirOverride
    {
        get { return GlideConfig.SettingsDirOverride; }
        set { GlideConfig.SettingsDirOverride = value; }
    }
    public static string ExeOverride;
    public static int RestoreCalls { get { return CursorRestore.Calls; } }
    public static int StartedPid;
    static Process started;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    public static bool ShouldRun(bool moduleActive, bool toggleOn, bool hostRunning, bool gameModeActive)
    {
        return GlideConfig.ShouldRun(moduleActive, toggleOn, hostRunning, gameModeActive);
    }

    public static string WriteSettings(int material, int size) { return GlideConfig.WriteSettings(material, size); }

    public static string FindExe()
    {
        if (!string.IsNullOrEmpty(ExeOverride)) return ExeOverride;
        try
        {
            string[] roots = {
                Path.Combine(Store.Dir ?? "", "modules", "glide", "Glide.exe"),
                Path.Combine(Path.GetDirectoryName(Store.Exe) ?? "", "modules", "glide", "Glide.exe"),
                Path.Combine(Modules.Dir ?? "", "glide", "Glide.exe")
            };
            foreach (var p in roots)
            {
                if (!string.IsNullOrEmpty(p) && File.Exists(p)) return Path.GetFullPath(p);
            }
        }
        catch { }
        return "";
    }

    public static void Reload()
    {
        try
        {
            IntPtr hwnd = FindWindow(WindowClass, null);
            if (hwnd != IntPtr.Zero) PostMessage(hwnd, ReloadMsg, IntPtr.Zero, IntPtr.Zero);
        }
        catch { }
    }

    public static bool OurProcessAlive()
    {
        try { return started != null && !started.HasExited; } catch { return false; }
    }

    public static void ApplyFromSettings()
    {
        Settings s = null;
        try { s = Store.LoadSettings(); } catch { s = new Settings(); }
        bool host = false;
        try { host = HostApp.Current != null || Store.HostRunning(); } catch { }
        bool game = false;
        try { game = Modules.IsLoaded(Modules.GameMode) && GameMode.Active; } catch { }
        bool want = ShouldRun(Modules.Active(Modules.Glide), s != null && s.glideOn, host, game);
        if (want) Start();
        else Stop();
    }

    public static void Start()
    {
        try
        {
            Settings s = Store.LoadSettings();
            WriteSettings(s.glideMaterial, s.glideSize);
            if (SkipProcessForTest) { Reload(); return; }
            if (OurProcessAlive()) { Reload(); return; }
            // A Glide the user started themselves is left alone. A second launch would only open the panel.
            if (FindWindow(WindowClass, null) != IntPtr.Zero) return;
            string exe = FindExe();
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return;
            var psi = new ProcessStartInfo(exe, "--quiet")
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(exe) ?? "",
                CreateNoWindow = true
            };
            started = Process.Start(psi);
            StartedPid = started == null ? 0 : started.Id;
            Reload();
        }
        catch (Exception ex) { try { Crash.Log("glide start", ex); } catch { } }
    }

    public static void Stop()
    {
        bool ours = false;
        try { ours = started != null; } catch { }
        try
        {
            if (!SkipProcessForTest) StopOurProcess();
        }
        catch { }
        // Restore when we stopped our own Glide, or when no Glide window is left.
        // A Glide the user started themselves is left running, and its cursor stays.
        try
        {
            if (ours || FindWindow(WindowClass, null) == IntPtr.Zero) CursorRestore.Apply();
        }
        catch { try { CursorRestore.Apply(); } catch { } }
        started = null;
        StartedPid = 0;
    }

    static void StopOurProcess()
    {
        Process p = started;
        started = null;
        if (p == null) return;
        int pid = 0;
        try { pid = p.Id; } catch { }
        try
        {
            IntPtr hwnd = FindWindow(WindowClass, null);
            if (hwnd != IntPtr.Zero)
            {
                uint owner = 0;
                GetWindowThreadProcessId(hwnd, out owner);
                if (owner == (uint)pid) PostMessage(hwnd, 0x0010, IntPtr.Zero, IntPtr.Zero);   // WM_CLOSE
            }
        }
        catch { }
        try
        {
            if (!p.HasExited && !p.WaitForExit(2500))
            {
                // Only the process DeskPods started. Never a Glide the user launched, never another app.
                if (pid > 0 && IsOurGlide(p, pid)) p.Kill();
                try { p.WaitForExit(1500); } catch { }
            }
        }
        catch { }
        try { p.Dispose(); } catch { }
    }

    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

    static bool IsOurGlide(Process p, int pid)
    {
        try
        {
            if (p == null || pid <= 0) return false;
            if (p.Id != pid) return false;
            string path = "";
            try { path = p.MainModule.FileName; } catch { }
            string want = FindExe();
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(want)) return false;
            return string.Equals(Path.GetFullPath(path), Path.GetFullPath(want), StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    public static void HostStarted()
    {
        try { CursorRestore.IfGlideNotRunning(); } catch { }
        ApplyFromSettings();
    }

    public static void HostStopping()
    {
        Stop();
    }

    public static void GameModeChanged()
    {
        ApplyFromSettings();
    }
}
