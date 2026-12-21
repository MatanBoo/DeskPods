using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// Settings pages: Modules, and the Verify / folder buttons on About.
partial class ManagerWindow
{
    public static Func<string, string, bool> TestConfirmModuleDelete;
    string verifyText = "";
    bool verifyProblem;
    bool verifyBusy;
    bool repairBusy;

    public void FillModules(StackPanel sp)
    {
        Modules.Boot();
        var intro = UI.Lbl(L.T("כיבוי משאיר את הקבצים שלך במקום. מחיקה מסירה רק את קובץ המודול, לא את הקבצים והתיקיות שלך."), 12.5, false, 0.55);
        intro.TextWrapping = TextWrapping.Wrap; intro.Margin = new Thickness(6, 0, 6, 12); intro.Tag = "modules-intro";
        sp.Children.Add(intro);
        if (Pkg.IsPackaged)
        {
            var store = UI.Lbl(L.T("הורדת מודולים מ-GitHub מנוהלת על ידי Microsoft Store."), 12.5, false, 0.7);
            store.TextWrapping = TextWrapping.Wrap; store.Margin = new Thickness(6, 0, 6, 12); store.Tag = "modules-store";
            sp.Children.Add(store);
        }
        foreach (var id in Modules.Ids)
        {
            string mid = id;
            bool present = Modules.Present(mid);
            bool on = present && Modules.Enabled(mid);
            string status = !present ? L.T("חסר מהמחשב") : (on ? L.T("פעיל") : L.T("כבוי"));
            var tg = Toggle(on, v => { Modules.SetEnabled(mid, v); BuildSettings(false); });
            tg.Tag = "toggle";
            if (!present) tg.IsHitTestVisible = false;
            var row = new StackPanel { Tag = "module:" + mid };
            row.Children.Add(SRow(L.T(Modules.TitleKey(mid)), status, tg, false));
            var btns = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            var del = UI.Btn(rd, L.T("מחק מהמחשב"), Color.FromArgb(0x2E, 255, 255, 255), Colors.White);
            del.Padding = new Thickness(14, 7, 14, 7); del.Margin = new Thickness(0, 0, 8, 8); del.Tag = "module-delete:" + mid;
            del.Click += delegate
            {
                string title = L.T("מחק מהמחשב");
                string msg = string.Format(L.T("למחוק את המודול \"{0}\"? הקבצים והתיקיות שלך לא יימחקו."), L.T(Modules.TitleKey(mid)));
                bool yes = TestConfirmModuleDelete != null ? TestConfirmModuleDelete(title, msg) : Dlg.Confirm(this, title, msg, L.T("מחק"), L.T("ביטול"), true);
                if (!yes) return;
                string err; Modules.Delete(mid, out err);
                BuildSettings(false);
            };
            btns.Children.Add(del);
            if (Modules.GitHubInstallAllowed)
            {
                var inst = UI.Btn(rd, L.T("התקן מ-GitHub"), Accent, Colors.White);
                inst.Padding = new Thickness(14, 7, 14, 7); inst.Margin = new Thickness(0, 0, 8, 8); inst.Tag = "module-install:" + mid;
                inst.Click += delegate
                {
                    string err;
                    bool ok = Modules.InstallFromGitHub(mid, out err);
                    verifyText = ok ? L.T("המודול הותקן ונבדק ב-SHA-256.") : string.Format(L.T("ההתקנה נכשלה: {0}"), err);
                    BuildSettings(false);
                };
                btns.Children.Add(inst);
            }
            row.Children.Add(btns);
            sp.Children.Add(Card(row));
        }
    }

    public void AddAboutTools(StackPanel sp)
    {
        var box = new StackPanel { Margin = new Thickness(0, 4, 0, 4) };
        var hint = UI.Lbl(L.T("בודק את DeskPods ואת כל קובצי הקהילה שמותקנים במחשב."), 12.5, false, 0.55);
        hint.TextWrapping = TextWrapping.Wrap; hint.Tag = "verify-hint"; box.Children.Add(hint);
        var actions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        var verify = UI.Btn(rd, L.T("אימות"), Accent, Colors.White);
        verify.Padding = new Thickness(18, 9, 18, 9); verify.Margin = new Thickness(0, 0, 10, 8); verify.Tag = "about-verify"; verify.FontSize = 14.5; verify.FontWeight = FontWeights.SemiBold;
        var result = UI.Lbl(verifyText ?? "", 13, false, 0.85); result.Tag = "verify-result"; result.TextWrapping = TextWrapping.Wrap; result.Margin = new Thickness(0, 8, 0, 0);
        var repair = UI.Btn(rd, L.T("תיקון"), Accent, Colors.White);
        repair.Padding = new Thickness(18, 9, 18, 9); repair.Margin = new Thickness(0, 8, 10, 8); repair.Tag = "about-repair"; repair.FontSize = 14.5;
        repair.Visibility = verifyProblem ? Visibility.Visible : Visibility.Collapsed;
        var repairHint = UI.Lbl(L.T("הקבצים הנוכחיים יגובו לפני ההחלפה. הקבצים, התיקיות וההגדרות שלך לא ישתנו."), 12, false, 0.48);
        repairHint.Tag = "repair-hint"; repairHint.TextWrapping = TextWrapping.Wrap;
        repairHint.Visibility = verifyProblem ? Visibility.Visible : Visibility.Collapsed;
        verify.Click += delegate
        {
            if (verifyBusy) return;
            verifyBusy = true; verify.IsEnabled = false; result.Text = L.T("בודק…");
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                VerifyReport rep = null;
                try { rep = Verify.Run(); } catch (Exception ex) { rep = new VerifyReport { Problem = true, Summary = L.T("נמצאה בעיה"), Checked = ex.Message }; }
                var got = rep;
                try
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        verifyBusy = false; verify.IsEnabled = true;
                        verifyProblem = got != null && got.Problem;
                        verifyText = (got == null ? "" : got.Summary + "\n" + got.Checked);
                        result.Text = verifyText;
                        repair.Visibility = verifyProblem ? Visibility.Visible : Visibility.Collapsed;
                        repairHint.Visibility = repair.Visibility;
                    }));
                }
                catch { }
            });
        };
        repair.Click += delegate
        {
            if (repairBusy || !verifyProblem) return;
            repairBusy = true; repair.IsEnabled = false;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string err = "";
                bool ok = false;
                try
                {
                    var rep = Verify.Run();
                    ok = Verify.Repair(rep, out err);
                }
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        repairBusy = false; repair.IsEnabled = true;
                        if (ok) { verifyProblem = false; verifyText = L.T("התיקון הסתיים. הקבצים המקוריים שוחזרו, והעותק הקודם נשמר בגיבוי."); }
                        else verifyText = string.Format(L.T("התיקון נכשל: {0}"), err);
                        result.Text = verifyText;
                        repair.Visibility = verifyProblem ? Visibility.Visible : Visibility.Collapsed;
                        repairHint.Visibility = repair.Visibility;
                    }));
                }
                catch { }
            });
        };
        actions.Children.Add(verify);
        box.Children.Add(actions);
        box.Children.Add(result);
        box.Children.Add(repair);
        box.Children.Add(repairHint);

        var folders = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        folders.Children.Add(FolderBtn(L.T("תיקיית ערכות הנושא"), "about-folder-themes", ThemesDir));
        folders.Children.Add(FolderBtn(L.T("תיקיית הווידג'טים"), "about-folder-widgets", WidgetsDir));
        folders.Children.Add(FolderBtn(L.T("תיקיית התוכנה"), "about-folder-app", AppDir));
        box.Children.Add(folders);
        var fh = UI.Lbl(L.T("פותח את התיקייה בסייר הקבצים."), 12, false, 0.48); fh.Margin = new Thickness(0, 4, 0, 0); fh.Tag = "about-folder-hint";
        box.Children.Add(fh);
        sp.Children.Add(Card(box));
    }

    Button FolderBtn(string title, string tag, Func<string> dir)
    {
        var b = UI.Btn(rd, title, Color.FromArgb(0x2E, 255, 255, 255), Colors.White);
        b.Padding = new Thickness(14, 8, 14, 8); b.Margin = new Thickness(0, 0, 8, 8); b.Tag = tag; b.FontSize = 13.5;
        b.Click += delegate { OpenFolder(dir()); };
        return b;
    }
    public static string ThemesDir()
    {
        string d = Path.Combine(Store.Dir, "themes");
        try { Directory.CreateDirectory(d); } catch { }
        return d;
    }
    public static string WidgetsDir()
    {
        string d = CommunityStore.Dir;
        try { Directory.CreateDirectory(d); } catch { }
        return d;
    }
    public static string AppDir()
    {
        try { return Path.GetDirectoryName(Store.Exe) ?? Store.Dir; } catch { return Store.Dir; }
    }
    public static void OpenFolder(string dir)
    {
        try
        {
            if (string.IsNullOrEmpty(dir)) return;
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + dir + "\"") { UseShellExecute = true });
        }
        catch { }
    }

    public static FrameworkElement NetLabel(string key, WidgetsCfg cfg)
    {
        var t = UI.Lbl(WidgetNet.Label(key, cfg), 11.5, false, 0.62);
        t.Tag = "widget-net:" + key; t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.CharacterEllipsis;
        t.Height = 34; t.Margin = new Thickness(0, 4, 0, 0); t.ToolTip = t.Text;
        return t;
    }
}
