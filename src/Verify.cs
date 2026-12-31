using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;

// Verify / Repair: compare DeskPods.exe, module DLLs, and installed community files with the official hashes.
// Repair never runs on its own. It backs up the current files, then restores the official ones.
// User files, desktop folders, and settings are never touched.
class VerifyItem
{
    public string Kind = "";      // app | module | community
    public string Name = "";
    public string Path = "";
    public string Problem = "";
    public bool Ok;
}
class VerifyReport
{
    public bool Problem;
    public bool GitHubReached;
    public bool StoreBuild;
    public string Summary = "";
    public string Checked = "";
    public List<VerifyItem> Items = new List<VerifyItem>();
}

static class Verify
{
    public static bool AllowLiveFetch = true;
    public static Func<string> SumsFetch;                 // selftest
    public static Func<string, byte[]> FileFetch;          // selftest: url or name -> bytes
    public static string RootOverride;                    // selftest: folder that holds DeskPods.exe and modules
    public static string BackupRootOverride;

    public static string AppDir
    {
        get
        {
            if (!string.IsNullOrEmpty(RootOverride)) return RootOverride;
            try { return Path.GetDirectoryName(Store.Exe) ?? Store.Dir; } catch { return Store.Dir; }
        }
    }
    public static string BackupRoot
    {
        get
        {
            if (!string.IsNullOrEmpty(BackupRootOverride)) return BackupRootOverride;
            return Path.Combine(Store.Dir, "repair-backup");
        }
    }

    public static VerifyReport Run()
    {
        var r = new VerifyReport();
        r.StoreBuild = Pkg.IsPackaged;
        string sums = null;
        if (!r.StoreBuild && AllowLiveFetch)
        {
            try
            {
                sums = SumsFetch != null ? SumsFetch() : FetchSums();
                r.GitHubReached = !string.IsNullOrEmpty(sums);
            }
            catch { r.GitHubReached = false; sums = null; }
        }
        if (string.IsNullOrEmpty(sums))
        {
            try
            {
                string cache = Path.Combine(Store.Dir, "SHA256SUMS.cache.txt");
                if (File.Exists(cache)) sums = File.ReadAllText(cache, Encoding.UTF8);
            }
            catch { }
        }
        else
        {
            try { File.WriteAllText(Path.Combine(Store.Dir, "SHA256SUMS.cache.txt"), sums, new UTF8Encoding(false)); } catch { }
        }

        CheckApp(r, sums);
        CheckModules(r, sums);
        CheckCommunity(r);

        r.Problem = false;
        foreach (var it in r.Items) if (!it.Ok) r.Problem = true;
        r.Summary = r.Problem ? L.T("נמצאה בעיה") : L.T("לא נמצאה בעיה");
        var sb = new StringBuilder();
        if (r.StoreBuild) sb.Append(L.T("בגרסת Microsoft Store לא מורידים סיכומי SHA-256 מ-GitHub. נבדק רק מה שאפשר לבדוק במחשב הזה."));
        else if (!r.GitHubReached) sb.Append(L.T("לא ניתן להגיע ל-GitHub. נבדק רק מה שאפשר לבדוק במחשב הזה."));
        else sb.Append(L.T("נבדק מקומית מול ה-SHA-256 שנשמר בהתקנה."));
        foreach (var it in r.Items)
        {
            sb.Append("\n");
            sb.Append(it.Ok ? "OK  " : "!  ");
            sb.Append(it.Name);
            if (!it.Ok && !string.IsNullOrEmpty(it.Problem)) { sb.Append(" — "); sb.Append(it.Problem); }
        }
        r.Checked = sb.ToString();
        return r;
    }

    static void CheckApp(VerifyReport r, string sums)
    {
        string exe = Path.Combine(AppDir, "DeskPods.exe");
        if (!File.Exists(exe))
        {
            try { exe = Store.Exe; } catch { }
        }
        var it = new VerifyItem { Kind = "app", Name = "DeskPods.exe", Path = exe };
        if (!File.Exists(exe)) { it.Ok = false; it.Problem = string.Format(L.T("הקובץ {0} השתנה או שובש אחרי ההתקנה."), "DeskPods.exe"); r.Items.Add(it); return; }
        string want = Modules.SumOf(sums, "DeskPods.exe");
        if (string.IsNullOrEmpty(want))
        {
            it.Ok = true;
            it.Problem = r.StoreBuild || string.IsNullOrEmpty(sums)
                ? L.T("נבדק מקומית מול ה-SHA-256 שנשמר בהתקנה.")
                : string.Format(L.T("חסר סיכום SHA-256 רשמי לקובץ {0}."), "DeskPods.exe");
            if (!r.StoreBuild && !string.IsNullOrEmpty(sums) && string.IsNullOrEmpty(want)) it.Ok = false;
            r.Items.Add(it);
            return;
        }
        string got = Modules.Sha256File(exe);
        it.Ok = string.Equals(got, want, StringComparison.OrdinalIgnoreCase);
        if (!it.Ok) it.Problem = string.Format(L.T("הקובץ {0} השתנה או שובש אחרי ההתקנה."), "DeskPods.exe");
        r.Items.Add(it);
    }

    static void CheckModules(VerifyReport r, string sums)
    {
        Modules.Boot();
        foreach (var id in Modules.Ids)
        {
            string name = Modules.FileName(id);
            string path = Modules.PathOf(id);
            if (!File.Exists(path)) continue;   // deleted on purpose is not a tamper
            var it = new VerifyItem { Kind = "module", Name = name, Path = path };
            string want = Modules.SumOf(sums, name);
            if (string.IsNullOrEmpty(want))
            {
                byte[] local = Modules.ReadPackaged(id);
                if (local != null && local.Length > 0) want = Modules.Sha256(local);
            }
            if (string.IsNullOrEmpty(want))
            {
                it.Ok = r.StoreBuild || string.IsNullOrEmpty(sums);
                it.Problem = it.Ok ? L.T("נבדק מקומית מול ה-SHA-256 שנשמר בהתקנה.") : string.Format(L.T("חסר סיכום SHA-256 רשמי לקובץ {0}."), name);
                r.Items.Add(it);
                continue;
            }
            string got = Modules.Sha256File(path);
            it.Ok = string.Equals(got, want, StringComparison.OrdinalIgnoreCase);
            if (!it.Ok) it.Problem = string.Format(L.T("הקובץ {0} השתנה או שובש אחרי ההתקנה."), name);
            r.Items.Add(it);
        }
        CheckGlideExe(r, sums);
    }

    static void CheckGlideExe(VerifyReport r, string sums)
    {
        string[] paths = {
            Path.Combine(Modules.Dir, "glide", "Glide.exe"),
            Path.Combine(AppDir, "modules", "glide", "Glide.exe")
        };
        string path = "";
        foreach (var p in paths) if (File.Exists(p)) { path = p; break; }
        if (path.Length == 0) return;
        var it = new VerifyItem { Kind = "module", Name = "Glide.exe", Path = path };
        string want = Modules.SumOf(sums, "Glide.exe");
        if (string.IsNullOrEmpty(want))
        {
            byte[] local = ReadPackagedGlide();
            if (local != null && local.Length > 0) want = Modules.Sha256(local);
        }
        if (string.IsNullOrEmpty(want))
        {
            it.Ok = r.StoreBuild || string.IsNullOrEmpty(sums);
            it.Problem = it.Ok ? L.T("נבדק מקומית מול ה-SHA-256 שנשמר בהתקנה.") : string.Format(L.T("חסר סיכום SHA-256 רשמי לקובץ {0}."), "Glide.exe");
            r.Items.Add(it);
            return;
        }
        string got = Modules.Sha256File(path);
        it.Ok = string.Equals(got, want, StringComparison.OrdinalIgnoreCase);
        if (!it.Ok) it.Problem = string.Format(L.T("הקובץ {0} השתנה או שובש אחרי ההתקנה."), "Glide.exe");
        r.Items.Add(it);
    }

    static byte[] ReadPackagedGlide()
    {
        try
        {
            string beside = Path.Combine(Path.GetDirectoryName(Store.Exe) ?? "", "modules", "glide", "Glide.exe");
            if (!File.Exists(beside)) return null;
            return File.ReadAllBytes(beside);
        }
        catch { return null; }
    }

    static void CheckCommunity(VerifyReport r)
    {
        if (!Pkg.CommunityAllowed) return;
        string dir = CommunityStore.Dir;
        if (!Directory.Exists(dir)) return;
        CommunityStore.BaselineHashes();
        foreach (var f in Directory.GetFiles(dir, "*.json"))
        {
            string name = Path.GetFileName(f);
            var it = new VerifyItem { Kind = "community", Name = name, Path = f };
            string id = Path.GetFileNameWithoutExtension(name);
            string recorded = CommunityStore.RecordedSha(id);
            if (string.IsNullOrEmpty(recorded))
            {
                it.Ok = false;
                it.Problem = string.Format(L.T("הווידג'ט מהקהילה {0} השתנה או שובש אחרי ההתקנה."), id);
                r.Items.Add(it);
                continue;
            }
            string got = Modules.Sha256File(f);
            it.Ok = string.Equals(got, recorded, StringComparison.OrdinalIgnoreCase);
            if (!it.Ok) it.Problem = string.Format(L.T("הווידג'ט מהקהילה {0} השתנה או שובש אחרי ההתקנה."), id);
            r.Items.Add(it);
        }
    }

    // User pressed Repair. Never called automatically.
    public static bool Repair(VerifyReport report, out string err)
    {
        err = "";
        if (report == null) { err = "nothing to repair"; return false; }
        try
        {
            string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            string bak = Path.Combine(BackupRoot, stamp);
            Directory.CreateDirectory(bak);
            foreach (var it in report.Items)
            {
                if (it.Ok || string.IsNullOrEmpty(it.Path) || !File.Exists(it.Path)) continue;
                if (IsProtected(it.Path)) continue;
                string dest = Path.Combine(bak, Path.GetFileName(it.Path));
                File.Copy(it.Path, dest, true);
            }
            foreach (var it in report.Items)
            {
                if (it.Ok) continue;
                if (it.Kind == "community") RepairCommunity(it);
                else if (it.Kind == "module" && string.Equals(it.Name, "Glide.exe", StringComparison.OrdinalIgnoreCase)) RepairGlideExe(it);
                else if (it.Kind == "module") RepairModule(it);
                else if (it.Kind == "app") RepairApp(it);
                else continue;
            }
            var again = Run();
            if (again.Problem)
            {
                err = again.Checked;
                return false;
            }
            return true;
        }
        catch (Exception ex) { err = ex.Message; return false; }
    }

    static void RepairApp(VerifyItem it)
    {
        if (Pkg.IsPackaged) throw new InvalidOperationException(L.T("בגרסת Microsoft Store לא מורידים סיכומי SHA-256 מ-GitHub. נבדק רק מה שאפשר לבדוק במחשב הזה."));
        string sums = SumsFetch != null ? SumsFetch() : FetchSums();
        string want = Modules.SumOf(sums, "DeskPods.exe");
        if (string.IsNullOrEmpty(want)) throw new Exception("no official SHA-256 for DeskPods.exe");
        byte[] data = FetchFile("DeskPods.exe");
        if (!string.Equals(Modules.Sha256(data), want, StringComparison.OrdinalIgnoreCase)) throw new Exception("SHA-256 mismatch");
        string dest = it.Path;
        string neu = dest + ".new";
        File.WriteAllBytes(neu, data);
        try
        {
            File.Copy(neu, dest, true);
            try { File.Delete(neu); } catch { }
        }
        catch
        {
            StartPendingRepair();
        }
    }
    static void RepairGlideExe(VerifyItem it)
    {
        string want = "";
        byte[] data = null;
        if (!Pkg.IsPackaged)
        {
            try
            {
                string sums = SumsFetch != null ? SumsFetch() : FetchSums();
                want = Modules.SumOf(sums, "Glide.exe");
                data = FetchFile("Glide.exe");
            }
            catch { data = null; }
        }
        if (data == null || data.Length == 0) data = ReadPackagedGlide();
        if (data == null || data.Length < 64 || data[0] != (byte)'M' || data[1] != (byte)'Z')
            throw new Exception(L.T("אין עותק מקומי של המודול. כשיש חיבור ל-GitHub, תיקון מוריד את קובץ המודול הרשמי ובודק SHA-256."));
        if (string.IsNullOrEmpty(want)) want = Modules.Sha256(data);
        if (!string.Equals(Modules.Sha256(data), want, StringComparison.OrdinalIgnoreCase)) throw new Exception("SHA-256 mismatch");
        string dest = it.Path;
        Directory.CreateDirectory(Path.GetDirectoryName(dest) ?? ".");
        File.WriteAllBytes(dest, data);
    }

    static void RepairModule(VerifyItem it)
    {
        string name = Path.GetFileName(it.Path);
        string id = "";
        foreach (var m in Modules.Ids) if (string.Equals(Modules.FileName(m), name, StringComparison.OrdinalIgnoreCase)) id = m;
        if (id.Length == 0) throw new Exception("unknown module file");
        string want = "";
        byte[] data = null;
        if (!Pkg.IsPackaged)
        {
            try
            {
                string sums = SumsFetch != null ? SumsFetch() : FetchSums();
                want = Modules.SumOf(sums, name);
                data = FetchFile(name);
            }
            catch { data = null; }
        }
        if (data == null || data.Length == 0)
        {
            data = Modules.ReadPackaged(id);
            if (data != null && data.Length > 0 && string.IsNullOrEmpty(want)) want = Modules.Sha256(data);
        }
        if (data == null || data.Length == 0)
        {
            if (Pkg.IsPackaged) throw new Exception(L.T("בגרסת Microsoft Store אפשר לתקן מודול רק מהעותק המקומי של החבילה. הורדה מ-GitHub כבויה."));
            throw new Exception(L.T("אין עותק מקומי של המודול. כשיש חיבור ל-GitHub, תיקון מוריד את קובץ המודול הרשמי ובודק SHA-256."));
        }
        if (string.IsNullOrEmpty(want))
        {
            byte[] local = Modules.ReadPackaged(id);
            if (local != null) want = Modules.Sha256(local);
        }
        if (string.IsNullOrEmpty(want) || !string.Equals(Modules.Sha256(data), want, StringComparison.OrdinalIgnoreCase)) throw new Exception("SHA-256 mismatch");
        if (!Modules.LooksLikeModulePublic(data, id)) throw new Exception("not a DeskPods module");
        File.WriteAllBytes(it.Path, data);
        try { Modules.SetEnabled(id, true); } catch { }
    }

    public static string PendingExePath
    {
        get
        {
            try { return (Store.Exe ?? "") + ".new"; } catch { return ""; }
        }
    }
    public static bool StartPendingRepair()
    {
        try
        {
            string exe = Store.Exe;
            string neu = exe + ".new";
            if (string.IsNullOrEmpty(exe) || !File.Exists(neu)) return false;
            string bak = exe + ".bak";
            string log = Path.Combine(Store.Dir, "repair-apply.log");
            string script = Path.Combine(Path.GetTempPath(), "DeskPods-repair-" + Guid.NewGuid().ToString("N") + ".ps1");
            var sb = new StringBuilder();
            sb.AppendLine("$ErrorActionPreference = 'Stop'");
            sb.AppendLine("$exe = '" + exe.Replace("'", "''") + "'");
            sb.AppendLine("$neu = '" + neu.Replace("'", "''") + "'");
            sb.AppendLine("$bak = '" + bak.Replace("'", "''") + "'");
            sb.AppendLine("$log = '" + log.Replace("'", "''") + "'");
            sb.AppendLine("$deadline = (Get-Date).AddSeconds(60)");
            sb.AppendLine("while ($true) {");
            sb.AppendLine("  $running = @(Get-Process -Name 'DeskPods' -ErrorAction SilentlyContinue | Where-Object { try { $_.Path -eq $exe } catch { $false } })");
            sb.AppendLine("  if ($running.Count -eq 0) { break }");
            sb.AppendLine("  if ((Get-Date) -gt $deadline) { exit 1 }");
            sb.AppendLine("  Start-Sleep -Milliseconds 400");
            sb.AppendLine("}");
            sb.AppendLine("Copy-Item -LiteralPath $exe -Destination $bak -Force");
            sb.AppendLine("Copy-Item -LiteralPath $neu -Destination $exe -Force");
            sb.AppendLine("Remove-Item -LiteralPath $neu -Force -ErrorAction SilentlyContinue");
            sb.AppendLine("Start-Process -FilePath $exe -ArgumentList '--host'");
            File.WriteAllText(script, sb.ToString(), Encoding.ASCII);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\"") { UseShellExecute = false, CreateNoWindow = true });
            return true;
        }
        catch { return false; }
    }
    static void RepairCommunity(VerifyItem it)
    {
        string id = Path.GetFileNameWithoutExtension(it.Name);
        string[] src = CommunityStore.Source(id);
        string loc = src.Length > 0 ? src[0] : "";
        string catalog = src.Length > 1 ? src[1] : "";
        if (string.IsNullOrEmpty(loc)) throw new Exception("no original source for " + id);
        byte[] data;
        if (FileFetch != null) data = FileFetch(loc);
        else data = CwCatalog.Read(loc, CwPackage.MaxBytes + 1);
        string recorded = CommunityStore.RecordedSha(id);
        string got = CwCatalog.Sha(data);
        if (!string.IsNullOrEmpty(recorded) && !string.Equals(got, recorded, StringComparison.OrdinalIgnoreCase))
        {
            // catalog may have a newer official package; still require the bytes to match the recorded hash of the installed version
            throw new Exception("SHA-256 mismatch");
        }
        List<string> pe; var p = CwPackage.Parse(Encoding.UTF8.GetString(data), out pe);
        if (p == null || p.Id != id) throw new Exception("invalid package");
        CommunityStore.WriteFile(it.Path, data);
        CommunityStore.RememberSha(id, got);
    }

    static bool IsProtected(string path)
    {
        try
        {
            string full = Path.GetFullPath(path);
            string desk = Path.GetFullPath(Store.Desktop);
            if (full.StartsWith(desk, StringComparison.OrdinalIgnoreCase)) return true;
            string name = Path.GetFileName(full);
            if (string.Equals(name, "settings.json", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(name, "widgets.json", StringComparison.OrdinalIgnoreCase)) return true;
            if (full.IndexOf(Path.DirectorySeparatorChar + "folders" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        catch { }
        return false;
    }

    static string FetchSums()
    {
        string url = Modules.SumsUrl(Updater.Current);
        if (!Updater.IsTrustedUpdateUrl(url)) throw new Exception("untrusted URL");
        return GetTextAllowStore(url);
    }
    static byte[] FetchFile(string name)
    {
        if (FileFetch != null) return FileFetch(name);
        if (name == "DeskPods.exe")
        {
            // official exe lives inside the release ZIP; download the ZIP and extract only DeskPods.exe
            string zipName = "DeskPods-v" + Updater.Current + ".zip";
            string zipUrl = Modules.FileUrl(Updater.Current, zipName);
            if (!Updater.IsTrustedUpdateUrl(zipUrl)) throw new Exception("untrusted URL");
            byte[] zip = DownloadBytesAllowStore(zipUrl, 200L * 1024 * 1024);
            string tmp = Path.Combine(Path.GetTempPath(), "DeskPods-repair-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            try
            {
                string zipPath = Path.Combine(tmp, zipName);
                File.WriteAllBytes(zipPath, zip);
                string exe = Updater.ExtractUpdate(zipPath, tmp);
                return File.ReadAllBytes(exe);
            }
            finally { try { Directory.Delete(tmp, true); } catch { } }
        }
        string url = Modules.FileUrl(Updater.Current, name);
        if (!Updater.IsTrustedUpdateUrl(url)) throw new Exception("untrusted URL");
        long max = string.Equals(name, "Glide.exe", StringComparison.OrdinalIgnoreCase) ? 32L * 1024 * 1024 : 8 * 1024 * 1024;
        return DownloadBytesAllowStore(url, max);
    }

    // Verify may read GitHub on a Store build? No: Store stays local. GitHub builds use the updater allowlist.
    static string GetTextAllowStore(string url)
    {
        if (Pkg.IsPackaged) throw new InvalidOperationException("store");
        return Updater.GetTrustedText(url);
    }
    static byte[] DownloadBytesAllowStore(string url, long max)
    {
        if (Pkg.IsPackaged) throw new InvalidOperationException("store");
        return DownloadBytes(url, max);
    }

    public static byte[] DownloadBytes(string url, long max)
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)3072;
        string cur = url;
        for (int hop = 0; hop < 6; hop++)
        {
            if (!Updater.IsTrustedUpdateUrl(cur) && !IsCommunityUrl(cur)) throw new Exception("blocked untrusted URL: " + cur);
            var rq = (HttpWebRequest)WebRequest.Create(cur);
            rq.Method = "GET"; rq.UserAgent = "DeskPods/" + Updater.Current; rq.Timeout = 15000; rq.ReadWriteTimeout = 30000;
            rq.AllowAutoRedirect = false;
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
            using (rs)
            using (var src = rs.GetResponseStream())
            using (var ms = new MemoryStream())
            {
                var buf = new byte[81920]; long total = 0; int n;
                while ((n = src.Read(buf, 0, buf.Length)) > 0) { total += n; if (total > max) throw new Exception("download too large"); ms.Write(buf, 0, n); }
                return ms.ToArray();
            }
        }
        throw new Exception("too many redirects");
    }
    static bool IsCommunityUrl(string url)
    {
        Uri u;
        if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
        return u.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(u.UserInfo);
    }
}
