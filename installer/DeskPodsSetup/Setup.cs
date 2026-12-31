// DeskPods Setup - one-file, per-user installer (and uninstaller) for DeskPods.
// Built with the C# compiler that ships with Windows (.NET Framework 4.8, C# 5), exactly like DeskPods.exe itself:
// no SDK and no runtime to download. DeskPods.exe is embedded (GZip) with its SHA-256 and verified before it is written.
//   DeskPods-Setup.exe                      install / update (GUI)
//   (already installed: the window offers Update / Repair and Uninstall Completely)
//   DeskPods-Setup.exe --uninstall          uninstall (GUI)       [Uninstall.exe in the install folder does the same]
//   --silent  --dir <folder>  --no-launch  --no-startup  --desktop-shortcut  --remove-data     (unattended; exit code 0 = OK)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

class Opts
{
    public bool Silent, Uninstall, NoLaunch, Desktop, RemoveData, KeepData; public bool Startup = true; public string Dir;
    public static Opts Parse(string[] a)
    {
        var o = new Opts();
        for (int i = 0; i < a.Length; i++)
        {
            switch (a[i].ToLowerInvariant())
            {
                case "--silent": case "/s": case "/silent": case "--quiet": o.Silent = true; break;
                case "--uninstall": case "/uninstall": o.Uninstall = true; break;
                case "--no-launch": o.NoLaunch = true; break;
                case "--no-startup": o.Startup = false; break;
                case "--startup": o.Startup = true; break;
                case "--desktop-shortcut": o.Desktop = true; break;
                case "--remove-data": o.RemoveData = true; break;       // uninstall: also delete settings.json and every other file in the install folder
                case "--keep-data": o.KeepData = true; break;           // uninstall (GUI): start with "remove all app files and settings" switched off
                case "--dir": if (i + 1 < a.Length) o.Dir = a[++i]; break;
            }
        }
        return o;
    }
    public Opts Clone() { return (Opts)MemberwiseClone(); }
}

// ---------------------------------------------------------------- shell link (Unicode-safe shortcuts)
[ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLinkCoClass { }
[ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
interface IShellLinkW
{
    void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, int fFlags);
    void GetIDList(out IntPtr ppidl);
    void SetIDList(IntPtr pidl);
    void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cch);
    void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
    void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
    void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
    void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
    void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
    void GetHotkey(out short pwHotkey);
    void SetHotkey(short wHotkey);
    void GetShowCmd(out int piShowCmd);
    void SetShowCmd(int iShowCmd);
    void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cch, out int piIcon);
    void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
    void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
    void Resolve(IntPtr hwnd, int fFlags);
    void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
}
[ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("0000010b-0000-0000-C000-000000000046")]
interface IPersistFileW
{
    void GetClassID(out Guid pClassID);
    [PreserveSig] int IsDirty();
    void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, int dwMode);
    void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);
    void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
    void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
}

// ---------------------------------------------------------------- the actual install / uninstall work (no UI)
static class Core
{
    public delegate void Prog(double pct, string text);
    public static bool Pace;                 // GUI only: tiny pauses so the progress bar is readable
    public static bool WasRunning;
    public static string PendingSelfDelete;  // set by Uninstall: Uninstall.exe removes itself right after this process exits
    const string UninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DeskPods";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool He = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "he";
    public static string T(string en, string he) { return He ? he : en; }

    public static Stream Res(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
    public static string ResText(string name) { using (var s = Res(name)) using (var r = new StreamReader(s)) return r.ReadToEnd().Trim(); }
    public static string Version { get { return ResText("version.txt"); } }
    public static string Self { get { return Assembly.GetExecutingAssembly().Location; } }
    public static bool SelfIsUninstaller { get { return string.Equals(Path.GetFileName(Self), "Uninstall.exe", StringComparison.OrdinalIgnoreCase); } }
    public static string DefaultDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeskPods"); } }

    public static void Log(string s)
    {
        try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "DeskPods-Setup.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + s + Environment.NewLine); } catch { }
    }

    public static string ResolveDir(Opts o)
    {
        string d = o.Dir;
        if (string.IsNullOrEmpty(d))
        {
            if (SelfIsUninstaller) d = Path.GetDirectoryName(Self);
            else
            {
                try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\DeskPods")) { var v = k == null ? null : k.GetValue("InstallDir") as string; if (!string.IsNullOrEmpty(v) && File.Exists(Path.Combine(v, "DeskPods.exe"))) d = v; } } catch { }
            }
        }
        if (string.IsNullOrEmpty(d)) d = DefaultDir;
        return Path.GetFullPath(d).TrimEnd('\\');
    }

    static string Sha256(string path)
    {
        using (var sha = SHA256.Create()) using (var fs = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
    }

    static void Retry(Action a, string what)
    {
        Exception last = null;
        for (int i = 0; i < 15; i++) { try { a(); return; } catch (Exception e) { last = e; Thread.Sleep(300); } }
        throw new IOException(what + ": " + (last == null ? "" : last.Message), last);
    }

    static bool IsUnder(string file, string dir)
    {
        try { return Path.GetFullPath(file).StartsWith(dir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); } catch { return false; }
    }

    // closes the DeskPods that runs from this folder (politely first, then by force); other copies elsewhere are left alone
    static bool StopRunning(string dir)
    {
        var mine = new List<Process>();
        foreach (var p in Process.GetProcessesByName("DeskPods"))
        {
            string f = null; try { f = p.MainModule.FileName; } catch { }
            if (f != null && IsUnder(f, dir)) mine.Add(p);
        }
        if (mine.Count == 0) return false;
        try { using (var ev = EventWaitHandle.OpenExisting("Local\\DeskPodsHostQuit")) ev.Set(); } catch { }
        for (int i = 0; i < 40 && mine.Any(p => { try { return !p.HasExited; } catch { return false; } }); i++) Thread.Sleep(100);
        foreach (var p in mine) { try { if (!p.HasExited) { p.Kill(); p.WaitForExit(4000); } } catch { } }
        Thread.Sleep(300);
        return true;
    }

    static void MakeLink(string lnk, string target, string icon)
    {
        var sl = (IShellLinkW)new ShellLinkCoClass();
        try
        {
            sl.SetPath(target); sl.SetWorkingDirectory(Path.GetDirectoryName(target)); sl.SetDescription("DeskPods"); sl.SetIconLocation(icon, 0);
            ((IPersistFileW)sl).Save(lnk, true);
        }
        finally { Marshal.ReleaseComObject(sl); }
    }

    static string StartMenuLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "DeskPods.lnk"); } }
    static string DesktopLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "DeskPods.lnk"); } }

    static void Step(Prog p, double pct, string text) { if (p != null) p(pct, text); if (Pace) Thread.Sleep(220); }

    public static void Install(Opts o, string dir, Prog p)
    {
        Log("install -> " + dir + " (v" + Version + ")");
        string exe = Path.Combine(dir, "DeskPods.exe");
        Step(p, 6, T("Closing DeskPods if it is running…", "סוגר את DeskPods אם היא פתוחה…"));
        WasRunning = StopRunning(dir);
        Directory.CreateDirectory(dir);

        Step(p, 24, T("Unpacking DeskPods…", "מפרק את DeskPods…"));
        string tmp = exe + ".new";
        string want = ResText("payload.sha256").ToLowerInvariant();
        using (var gz = new GZipStream(Res("DeskPods.exe.gz"), CompressionMode.Decompress))
        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write)) gz.CopyTo(fs);

        Step(p, 44, T("Verifying the files…", "בודק את הקבצים…"));
        if (Sha256(tmp) != want) { try { File.Delete(tmp); } catch { } throw new InvalidDataException(T("The installer is damaged (checksum mismatch). Please download it again.", "קובץ ההתקנה פגום. הורד אותו שוב.")); }

        Step(p, 60, T("Installing…", "מתקין…"));
        if (File.Exists(exe)) { try { File.Copy(exe, exe + ".bak", true); } catch (Exception e) { Log("bak: " + e.Message); } }
        Retry(() => { if (File.Exists(exe)) File.Delete(exe); File.Move(tmp, exe); }, "DeskPods.exe");
        string ico = Path.Combine(dir, "deskpods.ico");
        using (var s = Res("deskpods.ico")) using (var fs = new FileStream(ico, FileMode.Create, FileAccess.Write)) s.CopyTo(fs);
        File.WriteAllText(Path.Combine(dir, "DeskPods RESTORE desktop.bat"), "@echo off\r\n\"%~dp0DeskPods.exe\" --restore-desktop\r\n", Encoding.ASCII);
        string modDir = Path.Combine(dir, "modules");
        Directory.CreateDirectory(modDir);
        foreach (var name in new[] { "DeskPods.Folders.dll", "DeskPods.Widgets.dll", "DeskPods.Games.dll", "DeskPods.Search.dll", "DeskPods.Locked.dll", "DeskPods.Community.dll", "DeskPods.Recycle.dll", "DeskPods.GameMode.dll", "DeskPods.Glide.dll" })
        {
            string dest = Path.Combine(modDir, name);
            string tmpMod = dest + ".new";
            using (var gzMod = new GZipStream(Res(name + ".gz"), CompressionMode.Decompress))
            using (var fsMod = new FileStream(tmpMod, FileMode.Create, FileAccess.Write)) gzMod.CopyTo(fsMod);
            Retry(() => { if (File.Exists(dest)) File.Delete(dest); File.Move(tmpMod, dest); }, name);
        }
        string glideDir = Path.Combine(modDir, "glide");
        Directory.CreateDirectory(glideDir);
        foreach (var extra in new[] { "Glide.exe", "LICENSE-Glide.txt" })
        {
            string dest = Path.Combine(glideDir, extra);
            string tmpExtra = dest + ".new";
            using (var gzExtra = new GZipStream(Res(extra + ".gz"), CompressionMode.Decompress))
            using (var fsExtra = new FileStream(tmpExtra, FileMode.Create, FileAccess.Write)) gzExtra.CopyTo(fsExtra);
            Retry(() => { if (File.Exists(dest)) File.Delete(dest); File.Move(tmpExtra, dest); }, extra);
        }
        try { File.Copy(Path.Combine(glideDir, "LICENSE-Glide.txt"), Path.Combine(dir, "LICENSE-Glide.txt"), true); } catch { }
        string un = Path.Combine(dir, "Uninstall.exe");
        if (!string.Equals(Path.GetFullPath(Self), un, StringComparison.OrdinalIgnoreCase)) Retry(() => File.Copy(Self, un, true), "Uninstall.exe");

        Step(p, 78, T("Creating shortcuts…", "יוצר קיצורי דרך…"));
        MakeLink(StartMenuLink, exe, ico);
        if (o.Desktop) MakeLink(DesktopLink, exe, ico);

        Step(p, 90, T("Finishing up…", "מסיים…"));
        using (var k = Registry.CurrentUser.CreateSubKey(@"Software\DeskPods")) k.SetValue("InstallDir", dir);
        using (var k = Registry.CurrentUser.CreateSubKey(UninstKey))
        {
            k.SetValue("DisplayName", "DeskPods");
            k.SetValue("DisplayVersion", Version);
            k.SetValue("Publisher", "MatanBoo");
            k.SetValue("DisplayIcon", ico);
            k.SetValue("InstallLocation", dir);
            k.SetValue("UninstallString", "\"" + un + "\" --uninstall");
            k.SetValue("QuietUninstallString", "\"" + un + "\" --uninstall --silent --remove-data");
            k.SetValue("URLInfoAbout", "https://github.com/MatanBoo/DeskPods");
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            k.SetValue("EstimatedSize", 1800, RegistryValueKind.DWord);
        }
        using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (o.Startup) k.SetValue("DeskPods", "\"" + exe + "\" --host"); else k.DeleteValue("DeskPods", false);
        }
        Step(p, 100, T("Done", "הסתיים"));
        Log("install OK");
    }

    // never wipe a folder that is not clearly a DeskPods install (marker file present) or that is a root / well-known user folder
    static bool SafeToWipe(string dir)
    {
        try
        {
            string d = Path.GetFullPath(dir).TrimEnd('\\');
            if (d.Length < 10 || string.Equals(Path.GetPathRoot(d).TrimEnd('\\'), d, StringComparison.OrdinalIgnoreCase)) return false;
            if (!File.Exists(Path.Combine(d, "DeskPods.exe")) && !File.Exists(Path.Combine(d, "Uninstall.exe"))) return false;
            var specials = new[] { Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.Windows, Environment.SpecialFolder.System };
            foreach (var sf in specials) { string s = Environment.GetFolderPath(sf).TrimEnd('\\'); if (s.Length > 0 && string.Equals(s, d, StringComparison.OrdinalIgnoreCase)) return false; }
            return true;
        }
        catch { return false; }
    }

    public static bool PendingWipe;
    public static string InstalledVersion()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(UninstKey)) { return k == null ? null : k.GetValue("DisplayVersion") as string; } } catch { return null; }
    }
    public static bool StartupEntryExists()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) { return k != null && k.GetValue("DeskPods") != null; } } catch { return false; }
    }
    public static bool DesktopLinkExists() { try { return File.Exists(DesktopLink); } catch { return false; } }

    public static void Uninstall(Opts o, string dir, Prog p)
    {
        bool wipe = o.RemoveData && SafeToWipe(dir);          // decided before any file is touched (needs the marker files)
        Log("uninstall <- " + dir + (wipe ? " (remove everything)" : " (keep settings)"));
        string exe = Path.Combine(dir, "DeskPods.exe");
        Step(p, 10, T("Giving you back your normal Windows desktop…", "מחזיר את שולחן העבודה הרגיל של Windows…"));
        if (File.Exists(exe))
        {
            try
            {
                var pr = Process.Start(new ProcessStartInfo(exe, "--uninstall --quiet") { UseShellExecute = false, WorkingDirectory = dir });
                if (pr != null && !pr.WaitForExit(30000)) { try { pr.Kill(); } catch { } }
            }
            catch (Exception e) { Log("DeskPods --uninstall: " + e.Message); }
        }
        Step(p, 40, T("Closing DeskPods…", "סוגר את DeskPods…"));
        StopRunning(dir);

        string un = Path.Combine(dir, "Uninstall.exe");
        if (wipe)
        {
            Step(p, 65, T("Removing all DeskPods files and settings…", "מסיר את כל הקבצים וההגדרות של DeskPods…"));
            foreach (var entry in Directory.GetFileSystemEntries(dir))
            {
                if (string.Equals(Path.GetFullPath(entry), un, StringComparison.OrdinalIgnoreCase)) continue;      // the running uninstaller is removed right after it exits
                string en = entry;
                Retry(() => { if (Directory.Exists(en)) Directory.Delete(en, true); else if (File.Exists(en)) File.Delete(en); }, Path.GetFileName(en));
            }
        }
        else
        {
            Step(p, 65, T("Removing the program…", "מסיר את התוכנה…"));
            string[] files = { "DeskPods.exe", "DeskPods.exe.bak", "DeskPods.exe.new", "deskpods.ico", "DeskPods RESTORE desktop.bat", "LICENSE-Glide.txt" };
            foreach (var f in files) { string fp = Path.Combine(dir, f); Retry(() => { if (File.Exists(fp)) File.Delete(fp); }, f); }
            try { foreach (var f in Directory.GetFiles(dir, "deskpods-*.profile")) File.Delete(f); } catch { }
            try
            {
                string md = Path.Combine(dir, "modules");
                if (Directory.Exists(md))
                {
                    foreach (var f in Directory.GetFiles(md, "DeskPods.*.dll")) File.Delete(f);
                    string gd = Path.Combine(md, "glide");
                    if (Directory.Exists(gd)) Directory.Delete(gd, true);
                    if (Directory.GetFileSystemEntries(md).Length == 0) Directory.Delete(md);
                }
            }
            catch { }
        }
        try { if (File.Exists(StartMenuLink)) File.Delete(StartMenuLink); } catch { }
        try { if (File.Exists(DesktopLink)) File.Delete(DesktopLink); } catch { }

        Step(p, 90, T("Cleaning up…", "מנקה…"));
        try { Registry.CurrentUser.DeleteSubKeyTree(UninstKey, false); } catch { }
        try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\DeskPods", false); } catch { }
        try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true)) { if (k != null) k.DeleteValue("DeskPods", false); } } catch { }
        if (string.Equals(Path.GetFullPath(Self), un, StringComparison.OrdinalIgnoreCase)) { PendingSelfDelete = dir; PendingWipe = wipe; }
        else
        {
            try { if (File.Exists(un)) File.Delete(un); } catch { }
            try { if (wipe) Directory.Delete(dir, true); else Directory.Delete(dir); } catch { }   // without "wipe" this only works when the folder is empty: settings are never removed
        }
        Step(p, 100, T("Done", "הסתיים"));
        Log("uninstall OK");
    }

    // Uninstall.exe cannot delete itself while it runs: a hidden cmd does it a moment after we exit (and removes the folder only if it is empty)
    public static void RunSelfDelete()
    {
        if (PendingSelfDelete == null) return;
        try
        {
            string args = "/c ping 127.0.0.1 -n 3 >nul & del /f /q \"" + Path.Combine(PendingSelfDelete, "Uninstall.exe") + "\" & rmdir " + (PendingWipe ? "/s /q " : "") + "\"" + PendingSelfDelete + "\"";
            Process.Start(new ProcessStartInfo("cmd.exe", args) { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
        }
        catch { }
    }

    public static void Launch(string dir)
    {
        try
        {
            string exe = Path.Combine(dir, "DeskPods.exe");
            Process.Start(new ProcessStartInfo(exe, WasRunning ? "--host" : "") { UseShellExecute = false, WorkingDirectory = dir });
        }
        catch (Exception e) { Log("launch: " + e.Message); }
    }

    public static int RunSilent(Opts o)
    {
        try
        {
            string dir = ResolveDir(o);
            if (o.Uninstall) Uninstall(o, dir, null);
            else { Install(o, dir, null); if (!o.NoLaunch) Launch(dir); }
            RunSelfDelete();
            return 0;
        }
        catch (Exception e) { Log("silent failed: " + e); return 1; }
    }
}

// ---------------------------------------------------------------- small custom controls
static class UI
{
    public static Color C(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
    public static SolidColorBrush B(string hex) { return new SolidColorBrush(C(hex)); }
    public static TextBlock Tx(string s, double size, string color, FontWeight? w)
    {
        return new TextBlock { Text = s, FontSize = size, Foreground = B(color), FontWeight = w ?? FontWeights.Normal, TextWrapping = TextWrapping.Wrap };
    }
    public static void Anim(DependencyObject o, DependencyProperty p, double to, int ms)
    {
        var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        ((IAnimatable)o).BeginAnimation(p, a);
    }
}

class GlowButton : Border
{
    TextBlock t; DropShadowEffect fx; ScaleTransform sc; bool down, enabled = true, hover; int kind; double baseBlur, baseOp;
    public event Action Click;
    public string Text { get { return t.Text; } set { t.Text = value; } }
    public bool Enabled { get { return enabled; } set { enabled = value; Opacity = value ? 1 : 0.45; IsHitTestVisible = value; } }
    // kind: 0 = primary (accent glow), 1 = neutral glass, 2 = destructive (red-tinted glass)
    public GlowButton(string text, int k)
    {
        Height = 50; CornerRadius = new CornerRadius(14); Cursor = Cursors.Hand; RenderTransformOrigin = new Point(0.5, 0.5);
        sc = new ScaleTransform(1, 1); RenderTransform = sc;
        t = new TextBlock { Text = text, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 18, 0), TextWrapping = TextWrapping.NoWrap };
        Child = t;
        SetKind(k);
        MouseEnter += delegate { hover = true; Scale(1.02); Paint(); };
        MouseLeave += delegate { hover = false; down = false; Scale(1.0); Paint(); };
        MouseLeftButtonDown += (s, e) => { down = true; Scale(0.98); e.Handled = true; };
        MouseLeftButtonUp += (s, e) => { bool was = down; down = false; Scale(1.02); e.Handled = true; if (was && enabled && Click != null) Click(); };
    }
    public void SetKind(int k)
    {
        kind = k; hover = false;
        if (kind == 0) { baseBlur = 22; baseOp = 0.55; fx = new DropShadowEffect { Color = UI.C("#FF0A84FF"), BlurRadius = baseBlur, ShadowDepth = 0, Opacity = baseOp }; }
        else if (kind == 2) { baseBlur = 14; baseOp = 0.25; fx = new DropShadowEffect { Color = UI.C("#FFFF453A"), BlurRadius = baseBlur, ShadowDepth = 0, Opacity = baseOp }; }
        else fx = null;
        Effect = fx; Paint();
    }
    void Paint()
    {
        if (kind == 0) { Background = new LinearGradientBrush(UI.C("#FF0A84FF"), UI.C("#FF6E5CFF"), 0); BorderThickness = new Thickness(0); t.Foreground = Brushes.White; }
        else if (kind == 2) { Background = UI.B(hover ? "#40FF453A" : "#26FF453A"); BorderBrush = UI.B("#66FF453A"); BorderThickness = new Thickness(1); t.Foreground = UI.B("#FFFF8A84"); }
        else { Background = UI.B(hover ? "#2AFFFFFF" : "#1AFFFFFF"); BorderBrush = UI.B("#22FFFFFF"); BorderThickness = new Thickness(1); t.Foreground = Brushes.White; }
        if (fx != null) { UI.Anim(fx, DropShadowEffect.BlurRadiusProperty, hover ? baseBlur * 1.6 : baseBlur, 160); UI.Anim(fx, DropShadowEffect.OpacityProperty, hover ? Math.Min(1.0, baseOp * 1.45) : baseOp, 160); }
    }
    void Scale(double v) { UI.Anim(sc, ScaleTransform.ScaleXProperty, v, 110); UI.Anim(sc, ScaleTransform.ScaleYProperty, v, 110); }
}

class Toggle : Border
{
    Border knob; TranslateTransform tt = new TranslateTransform(); public bool IsOn;
    public Toggle(bool on)
    {
        FlowDirection = FlowDirection.LeftToRight;
        Width = 46; Height = 26; CornerRadius = new CornerRadius(13); Cursor = Cursors.Hand; VerticalAlignment = VerticalAlignment.Center;
        Background = new SolidColorBrush(Colors.Transparent);
        knob = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 0, 0), RenderTransform = tt };
        knob.Effect = new DropShadowEffect { BlurRadius = 6, ShadowDepth = 1, Opacity = 0.4 };
        Child = knob;
        Set(on, false);
        MouseLeftButtonDown += (s, e) => { e.Handled = true; };
        MouseLeftButtonUp += (s, e) => { e.Handled = true; Set(!IsOn, true); };
    }
    public void Set(bool on, bool animate)
    {
        IsOn = on; double x = on ? 20 : 0; Color c = UI.C(on ? "#FF0A84FF" : "#33FFFFFF");
        if (animate)
        {
            UI.Anim(tt, TranslateTransform.XProperty, x, 180);
            ((SolidColorBrush)Background).BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(c, TimeSpan.FromMilliseconds(180)));
        }
        else { tt.X = x; ((SolidColorBrush)Background).Color = c; }
    }
}

// ---------------------------------------------------------------- the window
enum Mode { Install, Repair, Uninstall }

class SetupWindow : Window
{
    const double TrackW = 416;
    Opts opts; string dir; Mode mode, startMode; bool busy, finished, failed; Action secAct;
    StackPanel content; TextBlock subT, status, pct; Border options, progressPanel, fill;
    GlowButton primary, secondary; Toggle tStartup, tDesk, tWipe; Grid btnRow;

    public SetupWindow(Opts o)
    {
        opts = o; dir = Core.ResolveDir(o);
        bool exists = File.Exists(Path.Combine(dir, "DeskPods.exe"));
        startMode = o.Uninstall ? Mode.Uninstall : (exists ? Mode.Repair : Mode.Install);
        Title = o.Uninstall ? "DeskPods Uninstall" : "DeskPods Setup";
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"); UseLayoutRounding = true; SnapsToDevicePixels = true;
        if (Core.He) FlowDirection = FlowDirection.RightToLeft;
        var iconSrc = LoadIcon(); if (iconSrc != null) Icon = iconSrc;

        var card = new Border
        {
            Width = 480, CornerRadius = new CornerRadius(20), Margin = new Thickness(24), BorderThickness = new Thickness(1), BorderBrush = UI.B("#33FFFFFF"),
            Background = new LinearGradientBrush(UI.C("#F21D2030"), UI.C("#EE12131B"), 90),
            Effect = new DropShadowEffect { BlurRadius = 34, ShadowDepth = 8, Opacity = 0.6, Color = Colors.Black }
        };
        var glow = new Border { CornerRadius = new CornerRadius(20), IsHitTestVisible = false, Background = new LinearGradientBrush(UI.C("#18FFFFFF"), UI.C("#00FFFFFF"), 90) };
        var body = new StackPanel { Margin = new Thickness(32, 28, 32, 28) };
        var shell = new Grid(); shell.Children.Add(glow); shell.Children.Add(body);
        card.Child = shell; Content = card;

        // header (the same in every mode)
        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var img = new Image { Width = 68, Height = 68, Source = iconSrc, VerticalAlignment = VerticalAlignment.Top, Effect = new DropShadowEffect { Color = UI.C("#FF0A84FF"), BlurRadius = 26, ShadowDepth = 0, Opacity = 0.45 } };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        head.Children.Add(img);
        var hs = new StackPanel { Margin = new Thickness(16, 2, 16, 0) }; Grid.SetColumn(hs, 1);
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(UI.Tx("DeskPods", 30, "#FFFFFFFF", FontWeights.SemiBold));
        var pill = new Border { CornerRadius = new CornerRadius(10), Background = UI.B("#330A84FF"), BorderBrush = UI.B("#660A84FF"), BorderThickness = new Thickness(1), Padding = new Thickness(9, 2, 9, 3), Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
        pill.Child = UI.Tx("v" + Core.Version, 12, "#FF8CC4FF", FontWeights.SemiBold);
        titleRow.Children.Add(pill);
        hs.Children.Add(titleRow);
        subT = UI.Tx("", 14, "#B3FFFFFF", null); subT.Margin = new Thickness(0, 4, 0, 0); hs.Children.Add(subT);
        head.Children.Add(hs);
        var close = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(Colors.Transparent), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(-6, -10, -10, 0) };
        close.Child = new TextBlock { Text = "\u2715", FontSize = 13, Foreground = UI.B("#99FFFFFF"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        close.MouseEnter += delegate { ((SolidColorBrush)close.Background).Color = UI.C("#33FFFFFF"); };
        close.MouseLeave += delegate { ((SolidColorBrush)close.Background).Color = Colors.Transparent; };
        close.MouseLeftButtonDown += (s, e) => e.Handled = true;
        close.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (!busy) Close(); };
        Grid.SetColumn(close, 1); head.Children.Add(close);
        body.Children.Add(head);

        content = new StackPanel(); body.Children.Add(content);
        ShowMode(startMode, false);

        card.MouseLeftButtonDown += (s, e) => { try { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); } catch { } };
        PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape && !busy) Close(); };
        Closing += (s, e) => { if (busy) e.Cancel = true; };
        Opacity = 0;
        var slide = new TranslateTransform(0, 16); card.RenderTransform = slide;
        Loaded += delegate { UI.Anim(this, OpacityProperty, 1, 260); UI.Anim(slide, TranslateTransform.YProperty, 0, 320); };
    }

    // builds the body for Install / Repair (already installed) / Uninstall
    void ShowMode(Mode m, bool animate)
    {
        mode = m; busy = false; finished = false; failed = false;
        content.Children.Clear(); options = null; tStartup = null; tDesk = null; tWipe = null;
        bool installed = File.Exists(Path.Combine(dir, "DeskPods.exe"));
        if (m == Mode.Install) subT.Text = Core.T("Your desktop, finally clean.", "שולחן העבודה שלך, סוף סוף נקי.");
        else if (m == Mode.Repair) subT.Text = Core.T("DeskPods is installed \u2013 update or repair it, or remove it.", "DeskPods מותקנת \u2013 אפשר לעדכן, לתקן או להסיר אותה.");
        else subT.Text = Core.T("Uninstall \u2013 your normal Windows desktop comes back.", "הסרה \u2013 שולחן העבודה הרגיל של Windows חוזר.");

        if (m == Mode.Install)
        {
            var feats = new StackPanel { Margin = new Thickness(0, 24, 0, 0) };
            string[][] f = {
                new[] { "Frosted glass folders right on your desktop", "תיקיות זכוכית ישירות על שולחן העבודה" },
                new[] { "Instant open & close, smooth on every monitor", "פתיחה וסגירה מיידית, חלק בכל מסך" },
                new[] { "Type to search \u00B7 Smart Sort \u00B7 custom colors", "חיפוש בהקלדה \u00B7 סידור חכם \u00B7 צבעים אישיים" },
                new[] { "100% offline \u2013 no accounts, no telemetry", "עובדת לגמרי אופליין \u2013 בלי חשבון ובלי טלמטריה" } };
            foreach (var row in f)
            {
                var r = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 9) };
                r.Children.Add(new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Margin = new Thickness(2, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, Fill = new LinearGradientBrush(UI.C("#FF0A84FF"), UI.C("#FF9F7BFF"), 45) });
                r.Children.Add(UI.Tx(Core.T(row[0], row[1]), 14, "#E6FFFFFF", null));
                feats.Children.Add(r);
            }
            content.Children.Add(feats);
        }
        else if (m == Mode.Repair)
        {
            string iv = Core.InstalledVersion();
            var info = new Border { Margin = new Thickness(0, 22, 0, 0), CornerRadius = new CornerRadius(14), Background = UI.B("#12FFFFFF"), BorderBrush = UI.B("#1AFFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(16, 12, 16, 12) };
            var ip = new StackPanel();
            ip.Children.Add(UI.Tx(Core.T("Installed version: ", "גרסה מותקנת: ") + (string.IsNullOrEmpty(iv) ? "?" : "v" + iv) + "   \u2192   " + Core.T("this setup: ", "ההתקנה הזו: ") + "v" + Core.Version, 13, "#F2FFFFFF", FontWeights.SemiBold));
            var ipt = UI.Tx(Core.T("Update / Repair closes DeskPods if it is running, puts a fresh, verified copy of the program in place and refreshes the shortcuts and Windows entries. Your settings and folders are kept.", "עדכון / תיקון סוגר את DeskPods אם היא פתוחה, מחליף את התוכנה בעותק תקין ומאומת ומרענן את הקיצורים והרישומים ב-Windows. ההגדרות והתיקיות שלך נשמרות."), 12, "#99FFFFFF", null);
            ipt.Margin = new Thickness(0, 6, 0, 0); ip.Children.Add(ipt);
            info.Child = ip; content.Children.Add(info);
        }

        if (m != Mode.Uninstall)
        {
            options = new Border { Margin = new Thickness(0, 14, 0, 0), CornerRadius = new CornerRadius(14), Background = UI.B("#12FFFFFF"), BorderBrush = UI.B("#1AFFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(16, 10, 16, 10) };
            var op = new StackPanel();
            tStartup = new Toggle(m == Mode.Install ? true : Core.StartupEntryExists());
            tDesk = new Toggle(m == Mode.Install ? false : Core.DesktopLinkExists());
            op.Children.Add(OptionRow(Core.T("Start DeskPods with Windows", "הפעל את DeskPods עם Windows"), tStartup, 0));
            op.Children.Add(OptionRow(Core.T("Add a desktop shortcut", "הוסף קיצור דרך בשולחן העבודה"), tDesk, 6));
            options.Child = op; content.Children.Add(options);
            string loc = (m == Mode.Install ? Core.T("Installs for your user only \u2013 no administrator rights needed.\n", "מתקין רק עבורך \u2013 בלי הרשאות מנהל.\n") : Core.T("Installed in: ", "מותקנת ב: ")) + dir;
            var locT = UI.Tx(loc, 12, "#80FFFFFF", null); locT.Margin = new Thickness(2, 14, 0, 0); content.Children.Add(locT);
        }
        else
        {
            options = new Border { Margin = new Thickness(0, 22, 0, 0), CornerRadius = new CornerRadius(14), Background = UI.B("#14FF453A"), BorderBrush = UI.B("#33FF453A"), BorderThickness = new Thickness(1), Padding = new Thickness(16, 12, 16, 12) };
            var op = new StackPanel();
            tWipe = new Toggle(!opts.KeepData);
            op.Children.Add(OptionRow(Core.T("Remove all app files and settings", "הסר את כל קבצי האפליקציה וההגדרות"), tWipe, 0));
            var wt = UI.Tx(Core.T("Deletes the whole DeskPods folder, including settings.json, so DeskPods is gone completely:", "מוחק את כל תיקיית DeskPods, כולל settings.json, כך ש-DeskPods נעלמת לגמרי:") + "\n" + dir + "\n" + Core.T("Your own files and the folders on your Desktop are not touched. Turn this off to keep your settings.", "הקבצים שלך והתיקיות בשולחן העבודה לא נוגעים. כבה את האפשרות כדי לשמור את ההגדרות."), 12, "#B3FFFFFF", null);
            wt.Margin = new Thickness(0, 8, 0, 0); op.Children.Add(wt);
            options.Child = op; content.Children.Add(options);
        }

        // progress
        progressPanel = new Border { Margin = new Thickness(0, 18, 0, 0), Visibility = Visibility.Collapsed };
        var pp = new StackPanel();
        var pr = new Grid();
        status = UI.Tx("", 13, "#CCFFFFFF", null); pct = UI.Tx("0%", 13, "#99FFFFFF", null); pct.HorizontalAlignment = HorizontalAlignment.Right; pct.TextWrapping = TextWrapping.NoWrap; status.Margin = new Thickness(0, 0, 44, 0);
        pr.Children.Add(status); pr.Children.Add(pct); pp.Children.Add(pr);
        var track = new Border { Height = 8, CornerRadius = new CornerRadius(4), Background = UI.B("#22FFFFFF"), Margin = new Thickness(0, 10, 0, 0), FlowDirection = FlowDirection.LeftToRight };
        fill = new Border { Height = 8, Width = 0, CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Left, Background = new LinearGradientBrush(UI.C("#FF0A84FF"), UI.C("#FF9F7BFF"), 0), Effect = new DropShadowEffect { Color = UI.C("#FF0A84FF"), BlurRadius = 12, ShadowDepth = 0, Opacity = 0.8 } };
        track.Child = fill; pp.Children.Add(track); progressPanel.Child = pp; content.Children.Add(progressPanel);

        // buttons
        btnRow = new Grid { Margin = new Thickness(0, 22, 0, 0) };
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        primary = new GlowButton("", 0); primary.Click += OnPrimary;
        secondary = new GlowButton("", 1); secondary.Margin = new Thickness(10, 0, 0, 0); secondary.Visibility = Visibility.Collapsed;
        secondary.Click += delegate { if (!busy && secAct != null) secAct(); };
        Grid.SetColumn(secondary, 1);
        btnRow.Children.Add(primary); btnRow.Children.Add(secondary);
        content.Children.Add(btnRow);

        if (m == Mode.Install) { primary.Text = Core.T("Install DeskPods", "התקן את DeskPods"); }
        else if (m == Mode.Repair)
        {
            primary.Text = Core.T("Update / Repair", "עדכון / תיקון");
            secondary.SetKind(2); secondary.Text = Core.T("Uninstall Completely", "הסרה מלאה"); secondary.Visibility = Visibility.Visible;
            secAct = delegate { ShowMode(Mode.Uninstall, true); };
        }
        else
        {
            primary.SetKind(2); primary.Text = Core.T("Uninstall DeskPods", "הסר את DeskPods");
            secondary.SetKind(1); secondary.Text = Core.T("Cancel", "ביטול"); secondary.Visibility = Visibility.Visible;
            secAct = delegate { if (startMode == Mode.Uninstall) Close(); else ShowMode(installed ? Mode.Repair : Mode.Install, true); };
        }

        if (animate)
        {
            content.Opacity = 0; UI.Anim(content, OpacityProperty, 1, 220);
            Dispatcher.BeginInvoke(new Action(() => { var wa = SystemParameters.WorkArea; Top = wa.Top + Math.Max(0, (wa.Height - ActualHeight) / 2); Left = wa.Left + Math.Max(0, (wa.Width - ActualWidth) / 2); }), System.Windows.Threading.DispatcherPriority.Loaded);
        }
    }

    Grid OptionRow(string text, Toggle t, double top)
    {
        var g = new Grid { Margin = new Thickness(0, top, 0, 0), MinHeight = 34 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var l = UI.Tx(text, 14, "#F2FFFFFF", null); l.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(l);
        Grid.SetColumn(t, 1); g.Children.Add(t);
        g.Cursor = Cursors.Hand; g.Background = Brushes.Transparent;
        g.MouseLeftButtonUp += (s, e) => { t.Set(!t.IsOn, true); };
        return g;
    }

    static BitmapSource LoadIcon()
    {
        try
        {
            using (var s = Core.Res("deskpods.ico"))
            {
                var ms = new MemoryStream(); s.CopyTo(ms); ms.Position = 0;
                var dec = new IconBitmapDecoder(ms, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                BitmapFrame best = null;
                foreach (var f in dec.Frames) if (best == null || f.PixelWidth > best.PixelWidth) best = f;
                return best;
            }
        }
        catch (Exception e) { Core.Log("icon: " + e.Message); return null; }
    }

    void OnPrimary()
    {
        if (finished && !failed)
        {
            if (mode != Mode.Uninstall) Core.Launch(dir);
            Close(); return;
        }
        StartWork();
    }

    void StartWork()
    {
        busy = true; failed = false; primary.Enabled = false; secondary.Visibility = Visibility.Collapsed;
        if (options != null) options.IsEnabled = false;
        progressPanel.Visibility = Visibility.Visible; status.Foreground = UI.B("#CCFFFFFF"); status.Text = Core.T("Preparing…", "מכין…");
        fill.Width = 0; pct.Text = "0%";
        var o2 = opts.Clone(); o2.Uninstall = mode == Mode.Uninstall;
        if (tStartup != null) { o2.Startup = tStartup.IsOn; o2.Desktop = tDesk.IsOn; }
        if (tWipe != null) o2.RemoveData = tWipe.IsOn;
        Core.Pace = true;
        var th = new Thread(() =>
        {
            string err = null;
            try
            {
                Core.Prog rep = (p, text) => Dispatcher.BeginInvoke(new Action(() => { status.Text = text; pct.Text = ((int)p) + "%"; UI.Anim(fill, WidthProperty, TrackW * p / 100.0, 260); }));
                if (o2.Uninstall) Core.Uninstall(o2, dir, rep); else Core.Install(o2, dir, rep);
            }
            catch (Exception ex) { err = ex.Message; Core.Log(ex.ToString()); }
            Dispatcher.BeginInvoke(new Action(() => Finished(err, o2)));
        });
        th.SetApartmentState(ApartmentState.STA); th.IsBackground = true; th.Start();
    }

    void Finished(string err, Opts done)
    {
        busy = false; primary.Enabled = true; secondary.Visibility = Visibility.Visible;
        secondary.SetKind(1); secondary.Text = Core.T("Close", "סגור"); secAct = delegate { Close(); };
        if (err != null)
        {
            failed = true; finished = false;
            status.Foreground = UI.B("#FFFF6B6B"); status.Text = Core.T("Something went wrong: ", "משהו השתבש: ") + err;
            primary.SetKind(mode == Mode.Uninstall ? 2 : 0); primary.Text = Core.T("Try again", "נסה שוב");
            if (options != null) options.IsEnabled = true;
            return;
        }
        finished = true;
        UI.Anim(fill, WidthProperty, TrackW, 260); pct.Text = "100%";
        if (mode == Mode.Uninstall)
        {
            status.Text = done.RemoveData ? Core.T("DeskPods was removed completely.", "DeskPods הוסרה לגמרי.") : Core.T("DeskPods was removed. Your settings were kept.", "DeskPods הוסרה. ההגדרות שלך נשמרו.");
            primary.SetKind(0); primary.Text = Core.T("Close", "סגור"); secondary.Visibility = Visibility.Collapsed;
        }
        else
        {
            status.Text = mode == Mode.Repair ? Core.T("DeskPods is updated and repaired!", "DeskPods עודכנה ותוקנה!") : Core.T("DeskPods is ready!", "DeskPods מוכנה!");
            primary.Text = Core.T("Launch DeskPods", "הפעל את DeskPods");
        }
    }
}

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        var o = Opts.Parse(args);
        if (Core.SelfIsUninstaller) o.Uninstall = true;
        try
        {
            if (o.Silent) return Core.RunSilent(o);
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (s, e) => { Core.Log("UI: " + e.Exception); e.Handled = true; };
            int rc = app.Run(new SetupWindow(o));
            Core.RunSelfDelete();
            return rc;
        }
        catch (Exception e) { Core.Log("fatal: " + e); return 1; }
    }
}
