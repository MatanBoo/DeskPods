using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// v0.14.0 version picker: Settings > Updates > "Choose a version". Lists every version published on GitHub Releases
// (MatanBoo/DeskPods only, the same allowlist, download, SHA-256 check and swap as the normal update), so the user can go back
// to an earlier version that worked better, or try versions. DeskPods is beta and changes fast; this is the safety net.
public class VerEntry { public UpdateInfo U; public DateTime Published; public bool Pre; }

static class VersionList
{
    public static Func<string> TestJson;   // selftest / screenshots: canned GitHub answer, nothing goes online
    static string S(Dictionary<string, object> d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o != null ? o.ToString() : null; }
    static bool B(Dictionary<string, object> d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o is bool && (bool)o; }
    // every published (not draft) release that has an official DeskPods-*.zip asset on GitHub, newest first
    public static List<VerEntry> Parse(string json)
    {
        var r = new List<VerEntry>();
        var arr = new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 }.DeserializeObject(json ?? "[]") as object[];
        if (arr == null) throw new Exception("unexpected GitHub response");
        foreach (var o in arr)
        {
            var rel = o as Dictionary<string, object>; if (rel == null || B(rel, "draft")) continue;
            string tag = S(rel, "tag_name"); if (string.IsNullOrEmpty(tag) || !tag.StartsWith("v", StringComparison.OrdinalIgnoreCase)) continue;
            string ver = tag.Substring(1);
            var assets = rel.ContainsKey("assets") ? rel["assets"] as object[] : null; if (assets == null) continue;
            UpdateInfo hit = null;
            foreach (var ao in assets)
            {
                var a = ao as Dictionary<string, object>; if (a == null) continue;
                string name = S(a, "name") ?? "", url = S(a, "browser_download_url");
                if (!name.StartsWith("DeskPods-", StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                if (!Updater.IsTrustedUpdateUrl(url)) continue;
                long size = 0; long.TryParse(S(a, "size") ?? "0", out size);
                string dg = S(a, "digest"); string sha = dg != null && dg.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? dg.Substring(7).ToLowerInvariant() : null;
                hit = new UpdateInfo { Version = ver, Tag = tag, HtmlUrl = S(rel, "html_url"), ZipUrl = url, ZipName = name, ZipSize = size, Sha256 = sha, Notes = S(rel, "body") };
                break;
            }
            if (hit == null) continue;
            if (!Updater.IsTrustedUpdateUrl(hit.HtmlUrl)) hit.HtmlUrl = Updater.ReleasesPage + "/tag/" + Uri.EscapeDataString(tag);
            DateTime pub = DateTime.MinValue; DateTime.TryParse(S(rel, "published_at") ?? "", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out pub);
            if (r.Any(x => Updater.CompareVersions(x.U.Version, ver) == 0)) continue;
            r.Add(new VerEntry { U = hit, Published = pub, Pre = B(rel, "prerelease") });
        }
        r.Sort((x, y) => -Updater.CompareVersions(x.U.Version, y.U.Version));
        return r;
    }
    public static List<VerEntry> Fetch()
    {
        if (Pkg.IsPackaged) return new List<VerEntry>();   // Microsoft Store builds do not list GitHub releases
        var t = TestJson; return Parse(t != null ? t() : Updater.ReleasesJson());
    }
    // "v0.14.0-beta (the newest version)" next to the newest one; the installed one says so too
    public static string Label(VerEntry e, List<VerEntry> all)
    {
        string s = "v" + e.U.Version;
        if (all != null && all.Count > 0 && Updater.CompareVersions(all[0].U.Version, e.U.Version) == 0) s += " (" + L.T("הגרסה העדכנית ביותר") + ")";
        return s;
    }
    public static bool IsCurrent(VerEntry e) { return Updater.CompareVersions(e.U.Version, Updater.Current) == 0; }
    public static bool IsOlder(VerEntry e) { return Updater.CompareVersions(e.U.Version, Updater.Current) < 0; }
    // before going back: a copy of the settings files (small files only) in <data>\backups\before-v<version>-<time>; nothing is deleted or changed
    public static string DirOverride;
    public static string BackupSettings(string toVersion)
    {
        string src = DirOverride ?? Store.Dir;
        string dst = Path.Combine(Path.Combine(src, "backups"), "before-v" + toVersion + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(dst);
        foreach (var f in Directory.GetFiles(src))
        {
            try
            {
                string e = Path.GetExtension(f).ToLowerInvariant();
                if (e != ".json" && e != ".tsv" && e != ".txt") continue;
                var fi = new FileInfo(f); if (fi.Length > 20L * 1024 * 1024) continue;
                File.Copy(f, Path.Combine(dst, fi.Name), false);
            }
            catch { }
        }
        return dst;
    }
}

partial class ManagerWindow
{
    StackPanel verHost; List<VerEntry> verList; string verErr; bool verBusy;
    public StackPanel VersionHostForTest { get { return verHost; } }
    FrameworkElement VersionPickerRow()
    {
        verHost = new StackPanel { Tag = "version-list" };
        var btn = SmallBtn(L.T("בחר גרסה"), false, () => LoadVersions()); btn.Tag = "version:pick"; btn.Margin = new Thickness(0, 0, 0, 0);
        var box = new StackPanel(); box.Children.Add(btn); box.Children.Add(verHost);
        PaintVersions();
        return SRow(L.T("בחירת גרסה"), L.T("DeskPods עדיין בבטא ומשתנה מהר. אם משהו נשבר בגרסה, אפשר לחזור לגרסה קודמת שעבדה טוב יותר, או לנסות גרסאות ולבחור את מה שמתאים לך. מותקנים רק קבצים רשמיים מ-GitHub, והתיקיות והקבצים שלך נשמרים."), box, false);
    }
    public void LoadVersions()
    {
        if (Pkg.IsPackaged) return;
        if (verBusy) return; verBusy = true; verErr = null; PaintVersions();
        ThreadPool.QueueUserWorkItem(_ =>
        {
            List<VerEntry> l = null; string err = null;
            try { l = VersionList.Fetch(); } catch (Exception ex) { err = Updater.FriendlyError(ex); }
            Dispatcher.BeginInvoke(new Action(() => { verBusy = false; verList = l; verErr = err; PaintVersions(); }));
        });
    }
    public void LoadVersionsNowForTest() { verList = VersionList.Fetch(); verErr = null; PaintVersions(); }
    void PaintVersions()
    {
        if (verHost == null) return;
        verHost.Children.Clear();
        if (verBusy) { verHost.Children.Add(Pad(UI.Lbl(L.T("טוען את רשימת הגרסאות…"), 12.5, false, 0.6))); return; }
        if (verErr != null) { verHost.Children.Add(Pad(UI.Lbl(string.Format(L.T("אי אפשר לטעון את הגרסאות: {0}"), verErr), 12.5, false, 0.7))); return; }
        if (verList == null) return;
        if (verList.Count == 0) { verHost.Children.Add(Pad(UI.Lbl(L.T("לא נמצאו גרסאות."), 12.5, false, 0.6))); return; }
        var list = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        foreach (var e in verList)
        {
            var ee = e; bool cur = VersionList.IsCurrent(e);
            var g = new Grid { Margin = new Thickness(0, 0, 0, 6), Tag = "version-row:" + e.U.Version };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 260 }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var b = new Border { CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(W((byte)(cur ? 0x22 : 0x14))), Padding = new Thickness(14, 9, 10, 9), Child = g };
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var nm = UI.Lbl(VersionList.Label(e, verList), 14.5, true, 1); nm.FlowDirection = L.Flow; sp.Children.Add(nm);
            string sub = e.Published > DateTime.MinValue ? e.Published.ToLocalTime().ToString("d", System.Globalization.CultureInfo.GetCultureInfo(L.Code)) : "";
            if (cur) sub = (sub.Length > 0 ? sub + " · " : "") + L.T("מותקנת עכשיו");
            if (sub.Length > 0) sp.Children.Add(UI.Lbl(sub, 12, false, 0.55));
            g.Children.Add(sp);
            if (!cur)
            {
                var ib = SmallBtn(VersionList.IsOlder(e) ? L.T("חזור לגרסה הזאת") : L.T("התקן"), !VersionList.IsOlder(e), () => InstallVersion(ee));
                ib.Margin = new Thickness(10, 0, 0, 0); ib.VerticalAlignment = VerticalAlignment.Center; ib.Tag = "version-install:" + e.U.Version; Grid.SetColumn(ib, 1); g.Children.Add(ib);
            }
            list.Children.Add(b);
        }
        verHost.Children.Add(list);
    }
    static FrameworkElement Pad(TextBlock t) { t.Margin = new Thickness(0, 8, 0, 0); t.TextWrapping = TextWrapping.Wrap; return t; }
    // older versions get a clear warning first; settings are copied to a backup folder before going back
    public static Func<string, string, int> TestAsk;   // selftest: (title, text) -> button
    public static Action<VerEntry> TestInstall;
    public void InstallVersion(VerEntry e)
    {
        if (Pkg.IsPackaged) return;
        if (e == null || updBusy || VersionList.IsCurrent(e)) return;
        bool older = VersionList.IsOlder(e);
        string title = older ? L.T("חזרה לגרסה קודמת") : L.T("התקנת גרסה");
        string msg = older
            ? string.Format(L.T("{0} ישנה יותר מהגרסה שלך ({1}). ייתכן שהיא לא מכירה הגדרות, ווידג'טים או תכונות שנוספו אחריה, והם לא יופיעו בה.\nהתיקיות והקבצים שלך לא ישתנו. לפני ההתקנה ההגדרות שלך יגובו, ואפשר לחזור לגרסה העדכנית בכל רגע מאותו מקום."), "v" + e.U.Version, "v" + Updater.Current)
            : string.Format(L.T("להתקין את {0} ולהפעיל מחדש את DeskPods?\nהקובץ הנוכחי יגובה כ-DeskPods.exe.bak, והתיקיות והקבצים שלך לא ישתנו."), "v" + e.U.Version);
        var ask = TestAsk;
        int r = ask != null ? ask(title, msg) : Dlg.Show(this, title, msg, new[] { older ? L.T("התקן בכל זאת") : L.T("התקן והפעל מחדש"), L.T("ביטול") }, 0, -1);
        if (r != 0) return;
        if (TestInstall != null) { TestInstall(e); return; }
        if (older) { try { VersionList.BackupSettings(e.U.Version); } catch (Exception ex) { SetUpd(string.Format(L.T("ההתקנה נכשלה: {0}"), ex.Message)); return; } }
        updBusy = true; SetUpd(L.T("מוריד את העדכון…"));
        var u = e.U;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            string dir = null, err = null;
            try { dir = Updater.Download(u); } catch (Exception ex) { err = Updater.FriendlyError(ex); }
            Dispatcher.BeginInvoke(new Action(() =>
            {
                updBusy = false;
                if (err != null) { SetUpd(string.Format(L.T("ההתקנה נכשלה: {0}"), err)); return; }
                string aerr;
                if (Updater.Apply(u, dir, out aerr)) { SetUpd(L.T("העדכון מוכן. DeskPods ייסגר ויעלה מחדש עם הגרסה החדשה…")); return; }
                SetUpd(aerr ?? "");
            }));
        });
    }
}
