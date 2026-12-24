using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Threading;

// ---------------------------------------------------------------- updates (opt-in): GitHub Releases of MatanBoo/DeskPods only
// DeskPods is offline by default. The only network code in the app lives in this file, and it runs only when the user
// clicks "Check for updates" in Settings or turned on "Automatic updates" (Settings.autoUpdate, off by default).
// Microsoft Store (MSIX) builds never use it: Pkg.IsPackaged is true, and every check, download and swap no-ops.
// The Store is the only updater for those builds. GitHub / portable / Setup.exe builds are unchanged.
public class UpdateInfo
{
    public string Version;     // "0.9.5-beta"
    public string Tag;         // "v0.9.5-beta"
    public string HtmlUrl;     // release page
    public string ZipUrl;      // DeskPods-*.zip asset
    public string ZipName;
    public long ZipSize;
    public string Sha256;      // from the asset "digest" ("sha256:..."), when GitHub provides it
    public string Notes;       // release notes (markdown body), saved for the "What's new" window after the update
}

static class Updater
{
    public const string Current = "0.14.6-beta";
    public const string ApiUrl = "https://api.github.com/repos/MatanBoo/DeskPods/releases";
    public const string ReleasesPage = "https://github.com/MatanBoo/DeskPods/releases";
    public const int CheckHours = 12;
    // every real HTTP request goes through Http() and bumps this (the self-test asserts it stays 0)
    public static int NetCalls;
    // last result of a check in this process (Settings shows it)
    public static UpdateInfo Found;
    public static string Status = "";

    public static readonly string[] LangKeys = {
        "ברוכים הבאים ל-DeskPods",
        "שולחן העבודה שלך, סוף סוף נקי. רק שתי בחירות קצרות ומתחילים.",
        "עדכונים אוטומטיים",
        "בדיקה אוטומטית של GitHub Releases לעדכונים (אפס טלמטריה; כשכבוי, DeskPods נשאר אופליין לגמרי).",
        "אפשר לשנות הכל בכל רגע בהגדרות.",
        "בואו נתחיל",
        "עדכונים",
        "עדכונים אוטומטיים (GitHub Releases)",
        "בודק פעם ב-12 שעות אם יצאה גרסה חדשה ומציע להתקין אותה. בלי טלמטריה; כשכבוי, DeskPods לא מתחבר לאינטרנט בכלל.",
        "בדוק עדכונים",
        "התקן עדכון",
        "גרסה נוכחית: {0}",
        "בודק עדכונים…",
        "הגרסה שלך עדכנית ({0})",
        "יש עדכון: {0}",
        "בדיקת העדכונים נכשלה: {0}",
        "לא ניתן להתחבר ל-GitHub. בדוק את החיבור לאינטרנט.",
        "מוריד את העדכון…",
        "העדכון מוכן. DeskPods ייסגר ויעלה מחדש עם הגרסה החדשה…",
        "ההתקנה נכשלה: {0}",
        "התיקייה של DeskPods מוגנת מכתיבה, לכן נפתח עמוד ההורדה ב-GitHub.",
        "להתקין את {0} ולהפעיל מחדש את DeskPods?\nהקובץ הנוכחי יגובה כ-DeskPods.exe.bak, והתיקיות והקבצים שלך לא ישתנו.",
        "התקן והפעל מחדש",
        "אחר כך",
        "יש עדכון ל-DeskPods",
        "גרסה {0} מוכנה. לחץ כאן כדי להתקין ולהפעיל מחדש.",
        "בדיקה אחרונה: {0}",
        "בדיקת עדכונים ידנית מ-GitHub Releases בלבד. DeskPods לא מתחבר לאינטרנט אלא אם לוחצים כאן או מפעילים עדכונים אוטומטיים.",
        "העדכונים מנוהלים אוטומטית על ידי Microsoft Store." };

    // ---- versions: "v0.9.2-beta", "0.9.2", "1.0.0", "1.0.0-rc.1"; 0.9.2 > 0.9.2-beta > 0.9.1-beta
    static void Parse(string v, out int[] nums, out string[] pre)
    {
        nums = new int[4]; pre = new string[0];
        if (string.IsNullOrEmpty(v)) return;
        v = v.Trim();
        if (v.StartsWith("v", StringComparison.OrdinalIgnoreCase)) v = v.Substring(1);
        int plus = v.IndexOf('+'); if (plus >= 0) v = v.Substring(0, plus);
        int dash = v.IndexOf('-');
        string core = dash >= 0 ? v.Substring(0, dash) : v;
        if (dash >= 0 && dash + 1 < v.Length) pre = v.Substring(dash + 1).Split('.');
        var parts = core.Split('.');
        for (int i = 0; i < parts.Length && i < 4; i++) { int n; nums[i] = int.TryParse(parts[i], out n) && n >= 0 ? n : 0; }
    }
    public static int CompareVersions(string a, string b)
    {
        int[] na, nb; string[] pa, pb;
        Parse(a, out na, out pa); Parse(b, out nb, out pb);
        for (int i = 0; i < 4; i++) if (na[i] != nb[i]) return na[i] < nb[i] ? -1 : 1;
        if (pa.Length == 0 && pb.Length == 0) return 0;
        if (pa.Length == 0) return 1;              // release > prerelease
        if (pb.Length == 0) return -1;
        for (int i = 0; i < Math.Min(pa.Length, pb.Length); i++)
        {
            int x, y; bool nx = int.TryParse(pa[i], out x), ny = int.TryParse(pb[i], out y);
            if (nx && ny) { if (x != y) return x < y ? -1 : 1; continue; }
            if (nx != ny) return nx ? -1 : 1;      // numeric identifiers sort before alphanumeric ones
            int c = string.Compare(pa[i], pb[i], StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c < 0 ? -1 : 1;
        }
        return pa.Length == pb.Length ? 0 : (pa.Length < pb.Length ? -1 : 1);
    }
    public static bool IsPrerelease(string v) { int[] n; string[] p; Parse(v, out n, out p); return p.Length > 0; }

    // ---- strict allowlist: HTTPS on GitHub hosts for this repository only
    public static bool IsTrustedUpdateUrl(string url)
    {
        if (string.IsNullOrEmpty(url)) return false;
        Uri u;
        if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
        if (u.Scheme != Uri.UriSchemeHttps || !u.IsDefaultPort || !string.IsNullOrEmpty(u.UserInfo)) return false;
        string host = u.Host.ToLowerInvariant(), path = u.AbsolutePath;
        if (host == "github.com") return path.StartsWith("/MatanBoo/DeskPods/", StringComparison.OrdinalIgnoreCase);
        if (host == "api.github.com") return path.StartsWith("/repos/MatanBoo/DeskPods/", StringComparison.OrdinalIgnoreCase);
        if (host == "objects.githubusercontent.com" || host == "release-assets.githubusercontent.com") return true;
        return false;
    }

    // ---- release selection (pure, used by the offline self-test with a canned JSON)
    static string S(Dictionary<string, object> d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o != null ? o.ToString() : null; }
    static bool B(Dictionary<string, object> d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o is bool && (bool)o; }
    public static UpdateInfo PickLatest(string releasesJson, string current)
    {
        var arr = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 }.DeserializeObject(releasesJson) as object[];
        if (arr == null) throw new Exception("unexpected GitHub response");
        bool allowPre = IsPrerelease(current);
        UpdateInfo best = null;
        foreach (var o in arr)
        {
            var r = o as Dictionary<string, object>; if (r == null) continue;
            if (B(r, "draft")) continue;
            if (B(r, "prerelease") && !allowPre) continue;
            string tag = S(r, "tag_name"); if (string.IsNullOrEmpty(tag)) continue;
            string ver = tag.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? tag.Substring(1) : tag;
            if (!allowPre && IsPrerelease(ver)) continue;
            if (CompareVersions(ver, current) <= 0) continue;
            if (best != null && CompareVersions(ver, best.Version) <= 0) continue;
            var assets = r.ContainsKey("assets") ? r["assets"] as object[] : null; if (assets == null) continue;
            UpdateInfo hit = null;
            foreach (var ao in assets)
            {
                var a = ao as Dictionary<string, object>; if (a == null) continue;
                string name = S(a, "name") ?? "", url = S(a, "browser_download_url");
                if (!name.StartsWith("DeskPods-", StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                if (!IsTrustedUpdateUrl(url)) continue;
                long size = 0; long.TryParse(S(a, "size") ?? "0", out size);
                string dg = S(a, "digest"); string sha = dg != null && dg.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? dg.Substring(7).ToLowerInvariant() : null;
                hit = new UpdateInfo { Version = ver, Tag = tag, HtmlUrl = S(r, "html_url"), ZipUrl = url, ZipName = name, ZipSize = size, Sha256 = sha, Notes = S(r, "body") };
                break;
            }
            if (hit == null) continue;
            if (!IsTrustedUpdateUrl(hit.HtmlUrl)) hit.HtmlUrl = ReleasesPage + "/tag/" + Uri.EscapeDataString(tag);
            best = hit;
        }
        return best;
    }

    // ---- automatic check schedule (pure)
    public static bool DueForCheck(string lastUtc, DateTime nowUtc)
    {
        if (string.IsNullOrEmpty(lastUtc)) return true;
        DateTime last;
        if (!DateTime.TryParse(lastUtc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out last)) return true;
        if (last > nowUtc.AddMinutes(5)) return true;   // clock moved back: check again
        return (nowUtc - last).TotalHours >= CheckHours;
    }
    public static bool ShouldAutoCheck(Settings s, DateTime nowUtc)
    {
        if (Pkg.IsPackaged) return false;   // Microsoft Store builds are updated only by the Store
        return s != null && s.autoUpdate && DueForCheck(s.lastUpdateCheckUtc, nowUtc);
    }
    public static string NowIso() { return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture); }

    // ---- HTTP (never called by --selftest)
    static HttpWebResponse Http(string url, string accept)
    {
        if (Pkg.IsPackaged) throw new InvalidOperationException("Microsoft Store builds do not download updates from GitHub.");
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)3072;
        string cur = url;
        for (int hop = 0; hop < 6; hop++)
        {
            if (!IsTrustedUpdateUrl(cur)) throw new Exception("blocked untrusted URL: " + cur);
            Interlocked.Increment(ref NetCalls);
            var rq = (HttpWebRequest)WebRequest.Create(cur);
            rq.Method = "GET"; rq.UserAgent = "DeskPods/" + Current; rq.Accept = accept; rq.Timeout = 15000; rq.ReadWriteTimeout = 30000;
            rq.AllowAutoRedirect = false;   // every redirect hop is checked against the allowlist
            rq.Headers["X-GitHub-Api-Version"] = "2022-11-28";
            HttpWebResponse rs;
            try { rs = (HttpWebResponse)rq.GetResponse(); }
            catch (WebException wex) { var er = wex.Response as HttpWebResponse; if (er == null) throw; rs = er; }
            int code = (int)rs.StatusCode;
            if (code >= 300 && code < 400)
            {
                string loc = rs.Headers["Location"]; rs.Close();
                if (string.IsNullOrEmpty(loc)) throw new Exception("redirect without location");
                cur = new Uri(new Uri(cur), loc).AbsoluteUri; continue;
            }
            if (code != 200) { rs.Close(); throw new Exception("HTTP " + code); }
            return rs;
        }
        throw new Exception("too many redirects");
    }
    // shared by the updater and the About page (release published_at). Same TLS and allowlist as every other GitHub call.
    public static string GetTrustedText(string url)
    {
        using (var rs = Http(url, "application/vnd.github+json"))
        using (var sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8))
            return sr.ReadToEnd();
    }
    public static string FriendlyError(Exception ex)
    {
        var w = ex as WebException;
        if (w != null && (w.Status == WebExceptionStatus.NameResolutionFailure || w.Status == WebExceptionStatus.ConnectFailure || w.Status == WebExceptionStatus.Timeout || w.Status == WebExceptionStatus.SecureChannelFailure))
            return L.T("לא ניתן להתחבר ל-GitHub. בדוק את החיבור לאינטרנט.");
        return ex.Message;
    }
    // v0.14.0 version picker: the whole releases list (background thread only)
    public static string ReleasesJson()
    {
        if (Pkg.IsPackaged) return "[]";
        using (var rs = Http(ApiUrl + "?per_page=100", "application/vnd.github+json"))
        using (var sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
    }
    // background thread only. Returns the newer release or null (up to date); records the check time.
    public static UpdateInfo Check()
    {
        if (Pkg.IsPackaged) return null;
        string json;
        using (var rs = Http(ApiUrl + "?per_page=30", "application/vnd.github+json"))
        using (var sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) json = sr.ReadToEnd();
        var info = PickLatest(json, Current);
        try { var s = Store.LoadSettings(); s.lastUpdateCheckUtc = NowIso(); Store.SaveSettings(s); } catch { }
        Found = info;
        return info;
    }

    // ---- download + verify
    public static string UpdDir { get { return Path.Combine(Path.GetTempPath(), "DeskPods-update"); } }
    public static bool VerifyExe(string path, bool requireProduct, out string why)
    {
        why = null;
        try
        {
            var fi = new FileInfo(path);
            if (!fi.Exists) { why = "DeskPods.exe missing in the ZIP"; return false; }
            if (fi.Length <= 100 * 1024) { why = "DeskPods.exe is too small (" + fi.Length + " bytes)"; return false; }
            var hd = new byte[2];
            using (var fs = File.OpenRead(path)) { if (fs.Read(hd, 0, 2) != 2) { why = "unreadable"; return false; } }
            if (hd[0] != (byte)'M' || hd[1] != (byte)'Z') { why = "not a Windows program (no MZ header)"; return false; }
            if (requireProduct)
            {
                var v = FileVersionInfo.GetVersionInfo(path);
                if (v.ProductName != "DeskPods") { why = "not a DeskPods build (" + v.ProductName + ")"; return false; }
            }
            return true;
        }
        catch (Exception ex) { why = ex.Message; return false; }
    }
    public static string Sha256File(string path)
    {
        using (var sha = SHA256.Create()) using (var fs = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
    }
    static bool IsModuleZipName(string n)
    {
        if (string.IsNullOrEmpty(n)) return false;
        foreach (var id in Modules.Ids) if (string.Equals(Modules.FileName(id), n, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
    // extracts DeskPods.exe, deskpods.ico and known module DLLs (by file name, to fixed paths: no zip-slip)
    public static string ExtractUpdate(string zip, string outDir)
    {
        Directory.CreateDirectory(outDir);
        string exe = Path.Combine(outDir, "DeskPods.exe"), ico = Path.Combine(outDir, "deskpods.ico");
        using (var fs = File.OpenRead(zip)) using (var za = new ZipArchive(fs, ZipArchiveMode.Read))
        {
            foreach (var e in za.Entries)
            {
                string n = e.Name; string dst = null;
                if (string.Equals(n, "DeskPods.exe", StringComparison.OrdinalIgnoreCase)) dst = exe;
                else if (string.Equals(n, "deskpods.ico", StringComparison.OrdinalIgnoreCase)) dst = ico;
                else if (IsModuleZipName(n))
                {
                    string md = Path.Combine(outDir, "modules"); Directory.CreateDirectory(md); dst = Path.Combine(md, n);
                }
                if (dst == null || e.Length > 200L * 1024 * 1024) continue;
                using (var src = e.Open()) using (var o = File.Create(dst)) src.CopyTo(o);
            }
        }
        return exe;
    }
    // background thread only: downloads + verifies, returns the folder holding the new DeskPods.exe
    public static string Download(UpdateInfo u)
    {
        if (Pkg.IsPackaged) return null;
        if (u == null || !IsTrustedUpdateUrl(u.ZipUrl)) throw new Exception("untrusted download URL");
        string dir = UpdDir;
        Directory.CreateDirectory(dir);
        string zip = Path.Combine(dir, "DeskPods-update.zip"), outDir = Path.Combine(dir, "new");
        try { if (File.Exists(zip)) File.Delete(zip); } catch { }
        try { if (Directory.Exists(outDir)) foreach (var f in Directory.GetFiles(outDir)) File.Delete(f); } catch { }
        using (var rs = Http(u.ZipUrl, "application/octet-stream"))
        using (var src = rs.GetResponseStream())
        using (var o = File.Create(zip))
        {
            var buf = new byte[81920]; long total = 0; int n;
            while ((n = src.Read(buf, 0, buf.Length)) > 0) { total += n; if (total > 200L * 1024 * 1024) throw new Exception("download too large"); o.Write(buf, 0, n); }
        }
        if (!string.IsNullOrEmpty(u.Sha256))
        {
            string h = Sha256File(zip);
            if (h != u.Sha256) throw new Exception("SHA-256 mismatch");
        }
        string exe = ExtractUpdate(zip, outDir);
        string why;
        if (!VerifyExe(exe, true, out why)) throw new Exception(why);
        return outDir;
    }

    // ---- swap: a small PowerShell helper waits for every DeskPods.exe from this folder to exit, backs up, copies, relaunches
    static string Q(string s) { return "'" + (s ?? "").Replace("'", "''") + "'"; }
    public static string BuildApplyScript(string targetExe, string newDir, string relaunchArgs, string logPath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# DeskPods update helper (generated). Waits for DeskPods to exit, backs up DeskPods.exe -> DeskPods.exe.bak, copies the new build, relaunches.");
        sb.AppendLine("$ErrorActionPreference = 'Stop'");
        sb.AppendLine("$exe = " + Q(targetExe));
        sb.AppendLine("$dir = Split-Path -Parent $exe");
        sb.AppendLine("$newExe = " + Q(Path.Combine(newDir, "DeskPods.exe")));
        sb.AppendLine("$newIco = " + Q(Path.Combine(newDir, "deskpods.ico")));
        sb.AppendLine("$bak = $exe + '.bak'");
        sb.AppendLine("$log = " + Q(logPath));
        sb.AppendLine("$relaunch = " + Q(relaunchArgs ?? ""));
        sb.AppendLine("function Log([string]$m) { try { Add-Content -LiteralPath $log -Value ((Get-Date).ToString('s') + '  ' + $m) -Encoding UTF8 } catch { } }");
        sb.AppendLine("function Start-DeskPods { try { if ($relaunch) { Start-Process -FilePath $exe -ArgumentList $relaunch -WorkingDirectory $dir } else { Start-Process -FilePath $exe -WorkingDirectory $dir } } catch { Log ('relaunch failed: ' + $_) } }");
        sb.AppendLine("Log ('update started: ' + $exe)");
        sb.AppendLine("$deadline = (Get-Date).AddSeconds(60)");
        sb.AppendLine("while ($true) {");
        sb.AppendLine("  $running = @(Get-Process -Name 'DeskPods' -ErrorAction SilentlyContinue | Where-Object { try { $_.Path -eq $exe } catch { $false } })");
        sb.AppendLine("  if ($running.Count -eq 0) { break }");
        sb.AppendLine("  if ((Get-Date) -gt $deadline) { Log 'DeskPods is still running after 60 s - update cancelled, nothing changed'; Start-DeskPods; exit 1 }");
        sb.AppendLine("  Start-Sleep -Milliseconds 400");
        sb.AppendLine("}");
        sb.AppendLine("try {");
        sb.AppendLine("  Copy-Item -LiteralPath $exe -Destination $bak -Force");
        sb.AppendLine("  Log 'backup written: DeskPods.exe.bak'");
        sb.AppendLine("} catch { Log ('backup failed - update cancelled, nothing changed: ' + $_); Start-DeskPods; exit 1 }");
        sb.AppendLine("try {");
        sb.AppendLine("  Copy-Item -LiteralPath $newExe -Destination $exe -Force");
        sb.AppendLine("  if (Test-Path -LiteralPath $newIco) { Copy-Item -LiteralPath $newIco -Destination (Join-Path $dir 'deskpods.ico') -Force }");
        sb.AppendLine("  $newMods = Join-Path (Split-Path -Parent $newExe) 'modules'");
        sb.AppendLine("  if (Test-Path -LiteralPath $newMods) { $dstMods = Join-Path $dir 'modules'; New-Item -ItemType Directory -Force -Path $dstMods | Out-Null; Copy-Item -Path (Join-Path $newMods '*') -Destination $dstMods -Force }");
        sb.AppendLine("  Log 'new DeskPods.exe copied'");
        sb.AppendLine("} catch {");
        sb.AppendLine("  Log ('copy failed, restoring the backup: ' + $_)");
        sb.AppendLine("  try { Copy-Item -LiteralPath $bak -Destination $exe -Force; Log 'backup restored' } catch { Log ('restore failed: ' + $_) }");
        sb.AppendLine("}");
        sb.AppendLine("Start-DeskPods");
        sb.AppendLine("Log 'done'");
        return sb.ToString();
    }
    // UI thread. true = the helper was started and DeskPods is exiting; false = handled another way (browser) or failed (err set)
    public static bool Apply(UpdateInfo u, string newDir, out string err)
    {
        err = null;
        if (Pkg.IsPackaged) return false;
        string exeDir = Path.GetDirectoryName(Store.Exe);
        if (!Store.DirWritable(exeDir))
        {
            OpenPage(u);
            err = L.T("התיקייה של DeskPods מוגנת מכתיבה, לכן נפתח עמוד ההורדה ב-GitHub.");
            return false;
        }
        try
        {
            string dir = UpdDir; Directory.CreateDirectory(dir);
            string ps1 = Path.Combine(dir, "apply-update.ps1"), log = Path.Combine(dir, "apply-update.log");
            bool host = false; try { host = Store.LoadSettings().hostMode; } catch { }
            File.WriteAllText(ps1, BuildApplyScript(Store.Exe, newDir, host ? "--host --just-updated" : "--just-updated", log), new UTF8Encoding(true));
            string psExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
            if (!File.Exists(psExe)) psExe = "powershell.exe";
            Process.Start(new ProcessStartInfo(psExe, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + ps1 + "\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = dir });
        }
        catch (Exception ex) { err = ex.Message; return false; }
        try { if (!string.IsNullOrEmpty(u.Notes)) File.WriteAllText(Path.Combine(Store.Dir, "whatsnew-v" + u.Version + ".txt"), u.Notes.Length > 8000 ? u.Notes.Substring(0, 8000) : u.Notes, new UTF8Encoding(false)); } catch { }
        ExitForUpdate();
        return true;
    }
    public static void OpenPage(UpdateInfo u)
    {
        if (Pkg.IsPackaged) return;
        string url = u != null && IsTrustedUpdateUrl(u.HtmlUrl) ? u.HtmlUrl : ReleasesPage;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }
    // close every DeskPods process cleanly so the files can be swapped (the guard sees a clean exit and does not restart the host)
    static void ExitForUpdate()
    {
        try { Take.MarkCleanExit(); } catch { }
        if (Program.IsHost)
        {
            var app = Application.Current;
            if (app != null) { app.Dispatcher.BeginInvoke(new Action(() => app.Shutdown())); return; }
            Environment.Exit(0);
        }
        try { if (Store.HostRunning()) Store.StopHost(); } catch { }
        var a2 = Application.Current;
        if (a2 != null) a2.Dispatcher.BeginInvoke(new Action(() => Environment.Exit(0))); else Environment.Exit(0);
    }

    // ---- automatic background check: only when Settings.autoUpdate is on, at most every 12 h, first one ~15 s after start
    static DispatcherTimer autoT;
    public static Action<UpdateInfo> OnAutoFound;
    public static void StartAuto(Dispatcher d)
    {
        if (Pkg.IsPackaged) return;   // no timer and no GitHub check in a Microsoft Store build
        if (autoT != null) return;
        autoT = new DispatcherTimer(DispatcherPriority.Background, d) { Interval = TimeSpan.FromSeconds(15) };
        autoT.Tick += (s, e) =>
        {
            if (Pkg.IsPackaged) { autoT.Stop(); return; }
            autoT.Interval = TimeSpan.FromMinutes(30);
            Settings st; try { st = Store.LoadSettings(); } catch { return; }
            if (!ShouldAutoCheck(st, DateTime.UtcNow)) return;     // autoUpdate off: no network call at all
            ThreadPool.QueueUserWorkItem(_ =>
            {
                UpdateInfo u = null;
                try { u = Check(); Status = u == null ? string.Format(L.T("הגרסה שלך עדכנית ({0})"), "v" + Current) : string.Format(L.T("יש עדכון: {0}"), "v" + u.Version); }
                catch (Exception ex) { Crash.Note("[update] auto check failed: " + ex.Message); }
                if (u != null) d.BeginInvoke(new Action(() => { var h = OnAutoFound; if (h != null) { try { h(u); } catch { } } }));
            });
        };
        autoT.Start();
    }
}
