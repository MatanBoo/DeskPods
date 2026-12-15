using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;

// ---------------------------------------------------------------- v0.11 locked folders: dialogs (same frosted-glass DialogWindow as the rest of DeskPods)
static class LockedUi
{
    public const string WarnTitle = "לפני שיוצרים תיקייה נעולה";
    public const string WarnText = "הסיסמה לא נשמרת בשום מקום ולא מגובה לשום ענן. הכול מוצפן רק על המחשב הזה.\nאם תשכח את הסיסמה, אי אפשר יהיה לשחזר את מה שבתיקייה: לא אתה, לא DeskPods ולא אף אחד אחר. זה באחריותך בלבד.";
    static string AccentHex() { try { var c = Gfx.Parse(Store.LoadSettings().accent); return string.Format("#FF{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); } catch { return "#FF0A84FF"; } }
    static ResourceDictionary Res()
    {
        string x = UI.RES.Replace("</ResourceDictionary>", @"
 <Style TargetType='PasswordBox'>
  <Setter Property='Foreground' Value='White'/><Setter Property='CaretBrush' Value='White'/><Setter Property='SelectionBrush' Value='#770A84FF'/>
  <Setter Property='Background' Value='#26FFFFFF'/><Setter Property='BorderBrush' Value='#22FFFFFF'/><Setter Property='BorderThickness' Value='1'/>
  <Setter Property='FontFamily' Value='Segoe UI'/><Setter Property='FontSize' Value='15'/><Setter Property='Padding' Value='12,9'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='PasswordBox'>
   <Border Background='{TemplateBinding Background}' CornerRadius='12' Padding='{TemplateBinding Padding}' BorderThickness='{TemplateBinding BorderThickness}' BorderBrush='{TemplateBinding BorderBrush}'>
    <ScrollViewer x:Name='PART_ContentHost' VerticalScrollBarVisibility='Disabled' HorizontalScrollBarVisibility='Disabled'/></Border>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType='CheckBox'>
  <Setter Property='Foreground' Value='#E6FFFFFF'/><Setter Property='FontFamily' Value='Segoe UI'/><Setter Property='FontSize' Value='14'/><Setter Property='Cursor' Value='Hand'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
   <Grid Background='Transparent'><Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>
    <Border x:Name='box' Width='20' Height='20' CornerRadius='6' BorderThickness='1.5' BorderBrush='#88FFFFFF' Background='#14FFFFFF' VerticalAlignment='Top' Margin='0,1,0,0'>
     <TextBlock x:Name='tick' Text='&#xE73E;' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='12' Foreground='White' HorizontalAlignment='Center' VerticalAlignment='Center' Visibility='Collapsed'/>
    </Border>
    <ContentPresenter Grid.Column='1' Margin='10,0,0,0' VerticalAlignment='Center'/>
   </Grid>
   <ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='box' Property='Background' Value='ACCENT'/><Setter TargetName='box' Property='BorderBrush' Value='ACCENT'/><Setter TargetName='tick' Property='Visibility' Value='Visible'/></Trigger></ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
</ResourceDictionary>").Replace("ACCENT", AccentHex());
        return (ResourceDictionary)XamlReader.Parse(x);
    }
    static TextBlock Label(string t) { var l = UI.Lbl(t, 13, false, 0.65); l.Margin = new Thickness(2, 10, 0, 6); return l; }
    static PasswordBox Pw() { return new PasswordBox { FlowDirection = FlowDirection.LeftToRight, MaxLength = 256 }; }
    static TextBlock ErrorLine() { return new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x7A, 0x70)), FontFamily = Glass.Ui, FontSize = 13, MinHeight = 34, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 8, 0, 0) }; }
    static CheckBox Check(string text, bool on)
    {
        return new CheckBox { IsChecked = on, Margin = new Thickness(0, 12, 0, 0), Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(Color.FromArgb(0xE6, 255, 255, 255)), FontFamily = Glass.Ui, FontSize = 14 } };
    }
    static StackPanel Panel() { var sp = new StackPanel { Margin = new Thickness(0, -12, 0, 18) }; sp.Resources = Res(); return sp; }
    static IntPtr Hwnd(Window w) { try { return new WindowInteropHelper(w).Handle; } catch { return IntPtr.Zero; } }
    // the "Unlock with Windows Hello" option is offered only on a PC where Hello is set up
    public static bool HelloOffered() { return VaultHello.Available(); }

    // ---- the warning (all 9 languages), with "Don't show this again" that is kept in settings.json
    public static bool Warn(Window owner)
    {
        if (Store.LoadSettings().lockWarnSkip) return true;
        var sp = Panel(); var cb = Check(L.T("אל תציג את האזהרה הזו שוב"), false); sp.Children.Add(cb);
        var d = new DialogWindow(owner, L.T(WarnTitle), L.T(WarnText), new[] { L.T("הבנתי, המשך"), L.T("ביטול") }, 0, -1, null, sp);
        d.ShowDialog();
        if (d.Result != 0) return false;
        if (cb.IsChecked == true) { var s = Store.LoadSettings(); s.lockWarnSkip = true; Store.SaveSettings(s); }
        return true;
    }

    // v0.13: the same warning style for other risky places (the community widget store)
    public static bool WarnBox(Window owner, string title, string text, bool skip, Action setSkip)
    {
        if (skip) return true;
        var sp = Panel(); var cb = Check(L.T("אל תציג את האזהרה הזו שוב"), false); sp.Children.Add(cb);
        var d = new DialogWindow(owner, title, text, new[] { L.T("הבנתי, המשך"), L.T("ביטול") }, 0, -1, null, sp);
        d.ShowDialog();
        if (d.Result != 0) return false;
        if (cb.IsChecked == true && setSkip != null) setSkip();
        return true;
    }

    // ---- create: name, password twice, optional Windows Hello. The new folder stays open (unlocked) so it can be filled right away.
    public static FolderCfg Create(Window owner, bool hasPos, double px, double py)
    {
        if (!Warn(owner)) return null;
        var all = Store.LoadAll(); string bn = L.T("תיקייה נעולה"), nm = bn; int i = 2;
        while (all.Any(f => f.name == nm)) nm = bn + " " + (i++);
        var sp = Panel();
        sp.Children.Add(Label(L.T("שם התיקייה")));
        var nameBox = new TextBox { Text = nm, MaxLength = 40, FlowDirection = L.Flow }; sp.Children.Add(nameBox);
        sp.Children.Add(Label(L.T("סיסמה (לפחות 6 תווים)"))); var p1 = Pw(); sp.Children.Add(p1);
        sp.Children.Add(Label(L.T("הקלד שוב את הסיסמה"))); var p2 = Pw(); sp.Children.Add(p2);
        CheckBox hello = null;
        if (HelloOffered()) { hello = Check(L.T("לפתוח גם עם Windows Hello (טביעת אצבע, פנים או PIN). הסיסמה תמיד תעבוד גם."), true); sp.Children.Add(hello); }
        var err = ErrorLine(); sp.Children.Add(err);
        var d = new DialogWindow(owner, L.T("תיקייה נעולה חדשה"), L.T("מה שתכניס לתיקייה הזו יוצפן במחשב שלך. כדי לפתוח אותה צריך את הסיסמה."), new[] { L.T("צור תיקייה נעולה"), L.T("ביטול") }, 0, -1, null, sp);
        d.FocusOnLoad = p1;
        FolderCfg made = null; bool helloFailed = false;
        d.Validate = r =>
        {
            if (r != 0) return true;
            string n = nameBox.Text.Trim();
            if (n.Length == 0) { err.Text = L.T("צריך לתת שם לתיקייה."); return false; }
            if (p1.Password.Length < LockedVault.MinPassword) { err.Text = L.T("הסיסמה צריכה להיות באורך 6 תווים לפחות."); p1.Focus(); return false; }
            if (p1.Password != p2.Password) { err.Text = L.T("הסיסמאות לא זהות. נסה שוב."); p2.Clear(); p2.Focus(); return false; }
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                var c = new FolderCfg { id = Guid.NewGuid().ToString("N").Substring(0, 8), name = n, locked = true, badge = LockedVault.LockGlyph, dir = "", hasPos = hasPos, px = px, py = py };
                LockedVault.Create(c.id, p1.Password);
                if (hello != null && hello.IsChecked == true) { string e2; if (!LockedVault.HelloEnable(c.id, null, out e2)) { helloFailed = true; Crash.Note("[locked] Windows Hello not enabled: " + e2); } }
                LockedVault.Attach(c);
                Store.Regenerate(c);
                try { LockedDesk.Ensure(c, true); } catch (Exception exD) { Crash.Log("locked desk folder", exD); }   // v0.11.1: a real Desktop folder that holds only the encrypted vault
                made = c; return true;
            }
            catch (Exception ex) { err.Text = ex.Message; return false; }
            finally { Mouse.OverrideCursor = null; }
        };
        d.ShowDialog();
        p1.Clear(); p2.Clear();
        if (made != null && helloFailed) Dlg.Info(owner, L.T("Windows Hello"), L.T("לא הצלחתי להפעיל את Windows Hello לתיקייה הזו. היא נפתחת עם הסיסמה, ואפשר לנסות שוב מהתפריט שלה."));
        return made;
    }

    // ---- unlock: password, or Windows Hello when it is on for this folder. A few wrong tries add a short wait.
    static int fails; static DateTime waitUntil = DateTime.MinValue;
    public static bool Unlock(Window owner, FolderCfg f) { return Unlock(owner, f, null); }
    public static bool Unlock(Window owner, FolderCfg f, string msg)
    {
        if (f == null || !f.locked || LockedVault.IsUnlocked(f.id)) return true;
        if (!LockedVault.Exists(f.id)) { Dlg.Info(owner, f.name, L.T("לא מצאתי את הקבצים המוצפנים של התיקייה הזו במחשב.")); return false; }
        bool hello = LockedVault.HelloOn(f.id) && HelloOffered();
        var sp = Panel(); var pw = Pw(); sp.Children.Add(pw); var err = ErrorLine(); sp.Children.Add(err);
        var btns = hello ? new[] { L.T("פתח"), L.T("Windows Hello"), L.T("ביטול") } : new[] { L.T("פתח"), L.T("ביטול") };
        var d = new DialogWindow(owner, f.name, msg ?? L.T("התיקייה נעולה. הקלד את הסיסמה כדי לפתוח אותה."), btns, 0, -1, null, sp);
        d.FocusOnLoad = pw;
        bool ok = false;
        d.Validate = r =>
        {
            if (hello && r == 1)
            {
                string e;
                if (LockedVault.UnlockWithHello(f.id, Hwnd(d), L.T("פתיחת התיקייה הנעולה") + " \"" + f.name + "\"", out e)) { ok = true; return true; }
                err.Text = e == "cancel" ? "" : e == "changed" ? L.T("Windows Hello השתנה במחשב הזה. פתח עם הסיסמה והפעל אותו מחדש מהתפריט של התיקייה.") : L.T("Windows Hello לא הצליח לפתוח את התיקייה. אפשר לפתוח עם הסיסמה.");
                return false;
            }
            if (r != 0) return true;
            if (DateTime.Now < waitUntil) { err.Text = string.Format(L.T("יותר מדי ניסיונות. נסה שוב בעוד {0} שניות."), Math.Max(1, (int)Math.Ceiling((waitUntil - DateTime.Now).TotalSeconds))); return false; }
            bool good;
            try { Mouse.OverrideCursor = Cursors.Wait; good = LockedVault.Unlock(f.id, pw.Password); }
            catch (Exception ex) { err.Text = L.T("הקבצים של התיקייה נפגעו או שונו מחוץ ל-DeskPods.") + " (" + ex.Message + ")"; return false; }
            finally { Mouse.OverrideCursor = null; }
            if (good) { fails = 0; ok = true; return true; }
            fails++; pw.Clear(); pw.Focus();
            if (fails >= 3) waitUntil = DateTime.Now.AddSeconds(Math.Min(60, 5 * (fails - 2)));
            err.Text = L.T("הסיסמה שגויה.");
            return false;
        };
        d.ShowDialog(); pw.Clear();
        return ok;
    }
    // asks for the folder's password and checks it; null = cancelled
    static string AskPassword(Window owner, FolderCfg f, string title, string msg, string okText, bool danger)
    {
        var sp = Panel(); var pw = Pw(); sp.Children.Add(Label(L.T("סיסמת התיקייה"))); sp.Children.Add(pw); var err = ErrorLine(); sp.Children.Add(err);
        var d = new DialogWindow(owner, title, msg, new[] { okText, L.T("ביטול") }, danger ? -1 : 0, danger ? 0 : -1, null, sp);
        d.FocusOnLoad = pw; string result = null;
        d.Validate = r =>
        {
            if (r != 0) return true;
            bool good; try { Mouse.OverrideCursor = Cursors.Wait; good = LockedVault.CheckPassword(f.id, pw.Password); } finally { Mouse.OverrideCursor = null; }
            if (!good) { err.Text = L.T("הסיסמה שגויה."); pw.Clear(); pw.Focus(); return false; }
            result = pw.Password; return true;
        };
        d.ShowDialog(); pw.Clear();
        return result;
    }
    public static bool ChangePassword(Window owner, FolderCfg f)
    {
        var sp = Panel();
        sp.Children.Add(Label(L.T("הסיסמה הנוכחית"))); var po = Pw(); sp.Children.Add(po);
        sp.Children.Add(Label(L.T("סיסמה חדשה (לפחות 6 תווים)"))); var p1 = Pw(); sp.Children.Add(p1);
        sp.Children.Add(Label(L.T("הקלד שוב את הסיסמה החדשה"))); var p2 = Pw(); sp.Children.Add(p2);
        var err = ErrorLine(); sp.Children.Add(err);
        var d = new DialogWindow(owner, L.T("שינוי סיסמה"), f.name, new[] { L.T("שנה סיסמה"), L.T("ביטול") }, 0, -1, null, sp);
        d.FocusOnLoad = po; bool ok = false;
        d.Validate = r =>
        {
            if (r != 0) return true;
            if (p1.Password.Length < LockedVault.MinPassword) { err.Text = L.T("הסיסמה צריכה להיות באורך 6 תווים לפחות."); p1.Focus(); return false; }
            if (p1.Password != p2.Password) { err.Text = L.T("הסיסמאות לא זהות. נסה שוב."); p2.Clear(); p2.Focus(); return false; }
            bool good; try { Mouse.OverrideCursor = Cursors.Wait; good = LockedVault.ChangePassword(f.id, po.Password, p1.Password); }
            catch (Exception ex) { err.Text = ex.Message; return false; }
            finally { Mouse.OverrideCursor = null; }
            if (!good) { err.Text = L.T("הסיסמה הנוכחית שגויה."); po.Clear(); po.Focus(); return false; }
            ok = true; return true;
        };
        d.ShowDialog(); po.Clear(); p1.Clear(); p2.Clear();
        if (ok) Dlg.Info(owner, L.T("שינוי סיסמה"), L.T("הסיסמה הוחלפה ✓"));
        return ok;
    }
    public static void ToggleHello(Window owner, FolderCfg f)
    {
        if (LockedVault.HelloOn(f.id))
        {
            LockedVault.HelloDisable(f.id);
            Dlg.Info(owner, L.T("Windows Hello"), L.T("Windows Hello כבוי לתיקייה הזו. אפשר לפתוח אותה רק עם הסיסמה."));
            return;
        }
        if (!HelloOffered()) { Dlg.Info(owner, L.T("Windows Hello"), L.T("Windows Hello לא מוגדר במחשב הזה.")); return; }
        string pw = null;
        if (!LockedVault.IsUnlocked(f.id)) { pw = AskPassword(owner, f, L.T("הפעל פתיחה עם Windows Hello"), f.name, L.T("הפעל"), false); if (pw == null) return; }
        string e;
        if (LockedVault.HelloEnable(f.id, pw, out e)) Dlg.Info(owner, L.T("Windows Hello"), L.T("מעכשיו אפשר לפתוח את התיקייה גם עם Windows Hello. הסיסמה תמיד תעבוד גם."));
        else Dlg.Info(owner, L.T("Windows Hello"), L.T("לא הצלחתי להפעיל את Windows Hello לתיקייה הזו. היא נפתחת עם הסיסמה, ואפשר לנסות שוב מהתפריט שלה.") + (string.IsNullOrEmpty(e) ? "" : "\n(" + e + ")"));
    }
    // remove the lock: everything is decrypted (and verified) into the folder's own Desktop directory and it becomes a regular DeskPods folder
    public static bool RemoveLock(Window owner, FolderCfg f)
    {
        string pw = AskPassword(owner, f, L.T("הסרת הנעילה"), L.T("כל הקבצים יפוענחו ויחזרו להיות קבצים רגילים בתיקייה בשולחן העבודה. אחרי זה התיקייה כבר לא תהיה מוגנת בסיסמה."), L.T("הסר נעילה"), true);
        if (pw == null) return false;
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            var probe = new FolderCfg { id = f.id, name = f.name };
            LockedDesk.SetBusy(f.id, true);   // the Desktop inbox leaves the folder alone while it is decrypted
            string dir = RealFolders.EnsureDir(probe);
            List<string> failed;
            var items = LockedVault.Unvault(f.id, pw, dir, out failed);
            if (items == null) { Mouse.OverrideCursor = null; Dlg.Info(owner, L.T("הסרת הנעילה"), L.T("הסיסמה שגויה.")); return false; }
            if (failed.Count > 0)
            {
                Mouse.OverrideCursor = null;
                Dlg.Info(owner, L.T("הסרת הנעילה"), L.T("חלק מהקבצים לא פוענחו, לכן התיקייה נשארה נעולה. מה שכבר פוענח נמצא כאן:") + "\n" + dir + "\n\n" + string.Join("\n", failed.Take(6)));
                return false;
            }
            var c = Store.Load(f.id) ?? f;
            c.locked = false; c.dir = probe.dir; c.apps = items; if (c.badge == LockedVault.LockGlyph) c.badge = "";
            Store.Regenerate(c);
            return true;
        }
        catch (Exception ex) { Mouse.OverrideCursor = null; Dlg.Info(owner, L.T("הסרת הנעילה"), ex.Message); return false; }
        finally { Mouse.OverrideCursor = null; LockedDesk.SetBusy(f.id, false); }
    }

    // ---- v0.11.2: lock an existing regular folder (same warning, password and Windows Hello as a new locked folder)
    public static bool LockExisting(Window owner, FolderCfg f)
    {
        if (f == null || f.locked || GamesHost.IsGames(f)) return false;
        string dir = f.dir;
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) { Dlg.Info(owner, f.name, L.T("לא מצאתי את התיקייה בשולחן העבודה.")); return false; }
        if (LockedDesk.Contents(dir).Any(p => Directory.Exists(p))) { Dlg.Info(owner, f.name, L.T("יש בתיקייה הזו תיקיות. אפשר לנעול רק תיקייה עם קבצים בלבד. הוצא את התיקיות ממנה ונסה שוב.")); return false; }
        if (!Warn(owner)) return false;
        var sp = Panel();
        sp.Children.Add(Label(L.T("סיסמה (לפחות 6 תווים)"))); var p1 = Pw(); sp.Children.Add(p1);
        sp.Children.Add(Label(L.T("הקלד שוב את הסיסמה"))); var p2 = Pw(); sp.Children.Add(p2);
        CheckBox hello = null;
        if (HelloOffered()) { hello = Check(L.T("לפתוח גם עם Windows Hello (טביעת אצבע, פנים או PIN). הסיסמה תמיד תעבוד גם."), true); sp.Children.Add(hello); }
        var err = ErrorLine(); sp.Children.Add(err);
        var d = new DialogWindow(owner, L.T("נעילת התיקייה") + " \"" + f.name + "\"", L.T("כל הקבצים בתיקייה יוצפנו. כל קובץ נמחק רק אחרי שהעותק המוצפן שלו נבדק. כדי לפתוח את התיקייה צריך את הסיסמה."), new[] { L.T("נעל את התיקייה"), L.T("ביטול") }, 0, -1, null, sp);
        d.FocusOnLoad = p1; string pw = null;
        d.Validate = r =>
        {
            if (r != 0) return true;
            if (p1.Password.Length < LockedVault.MinPassword) { err.Text = L.T("הסיסמה צריכה להיות באורך 6 תווים לפחות."); p1.Focus(); return false; }
            if (p1.Password != p2.Password) { err.Text = L.T("הסיסמאות לא זהות. נסה שוב."); p2.Clear(); p2.Focus(); return false; }
            pw = p1.Password; return true;
        };
        d.ShowDialog();
        bool wantHello = hello != null && hello.IsChecked == true;
        p1.Clear(); p2.Clear();
        if (pw == null) return false;
        var c = Store.Load(f.id) ?? f;
        string e1 = null, bk = null; List<string> left = null; List<AppCfg> res = null;
        LockedDesk.Toast(L.T("מצפין…"));
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            var task = System.Threading.Tasks.Task.Factory.StartNew(() => { res = LockedDesk.LockDirCore(c, dir, pw, out e1, out left, out bk); });
            while (!task.IsCompleted)
            {   // keep the UI alive while big files are encrypted
                var fr = new System.Windows.Threading.DispatcherFrame();
                System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => fr.Continue = false));
                System.Windows.Threading.Dispatcher.PushFrame(fr); System.Threading.Thread.Sleep(30);
            }
        }
        finally { Mouse.OverrideCursor = null; pw = null; }
        if (res == null)
        {
            Dlg.Info(owner, L.T("נעילת התיקייה"), L.T("הנעילה נכשלה. שום קובץ לא נמחק. עותק גיבוי נשמר כאן:") + "\n" + (bk ?? "-") + "\n\n" + (e1 ?? ""));
            if (c.locked) { try { Store.Regenerate(c); } catch { } }
            return c.locked;
        }
        if (wantHello) { string e2; if (!LockedVault.HelloEnable(c.id, null, out e2)) Crash.Note("[locked] Windows Hello not enabled: " + e2); }
        Store.Regenerate(c);
        try { HostApp.NotifyFolderChanged(c.id); } catch { }
        LockedVault.Lock(c.id);
        if (left != null && left.Count > 0) Dlg.Info(owner, L.T("נעילת התיקייה"), L.T("חלק מהקבצים לא הוצפנו ונשארו בתיקייה. עותק גיבוי של כל הקבצים נשמר כאן:") + "\n" + bk + "\n\n" + string.Join("\n", left.Take(6).Select(Path.GetFileName)));
        else LockedDesk.Toast(string.Format(L.T("התיקייה ננעלה. {0} קבצים הוצפנו."), res.Count));
        return true;
    }
    // a locked folder with encrypted files is never deleted (that would destroy them): remove the lock first
    public static bool CanDelete(Window owner, FolderCfg f)
    {
        if (f == null || !f.locked || !LockedVault.HasFiles(f.id)) return true;
        Dlg.Info(owner, L.T("מחיקת תיקייה"), L.T("בתיקייה הנעולה הזו יש עדיין קבצים מוצפנים. כדי לא לאבד אותם, קודם הסר את הנעילה (הקבצים יחזרו לתיקייה רגילה), ואז אפשר למחוק אותה."));
        return false;
    }
    // the folder's lock settings, for the folder menu / desktop icon menu; done(removedLock) runs after each action
    public static void AddSettingsItems(List<MItem> list, FolderCfg f, Window owner, Action before, Action<bool> done)
    {
        Action<Func<bool>> run = act => { if (before != null) before(); bool r = false; try { r = act(); } catch (Exception ex) { Crash.Log("locked folder", ex); } if (done != null) done(r); };
        list.Add(new MItem(L.T("שנה סיסמה"), "\uE8D7", () => run(() => { ChangePassword(owner, f); return false; })));
        if (HelloOffered() || LockedVault.HelloOn(f.id))
            list.Add(new MItem(LockedVault.HelloOn(f.id) ? L.T("כבה פתיחה עם Windows Hello") : L.T("הפעל פתיחה עם Windows Hello"), "\uE928", () => run(() => { ToggleHello(owner, f); return false; })));
        list.Add(new MItem(L.T("הסר נעילה"), "\uE785", () => run(() => RemoveLock(owner, f))) { Danger = true });
    }
    // the folder page in the DeskPods window: no item list for a locked folder, only its lock settings
    public static FrameworkElement ManagerCard(Window owner, FolderCfg f, ResourceDictionary rd, Color accent, Action<bool> changed)
    {
        var box = new Border { Background = new SolidColorBrush(Color.FromArgb(0x10, 255, 255, 255)), CornerRadius = new CornerRadius(18), Padding = new Thickness(20, 18, 20, 18), Margin = new Thickness(0, 14, 0, 0), Tag = "locked-card" };
        var sp = new StackPanel();
        var hd = new StackPanel { Orientation = Orientation.Horizontal };
        hd.Children.Add(new TextBlock { Text = LockedVault.LockGlyph, FontFamily = Glass.Icons, FontSize = 18, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
        hd.Children.Add(UI.Lbl(L.T("תיקייה נעולה"), 15.5, true, 1));
        sp.Children.Add(hd);
        var t = UI.Lbl(L.T("התוכן מוצפן ומופיע רק כשפותחים את התיקייה משולחן העבודה עם הסיסמה."), 13.5, false, 0.7); t.Margin = new Thickness(0, 8, 0, 4); sp.Children.Add(t);
        var t2 = UI.Lbl(LockedVault.HelloOn(f.id) ? L.T("Windows Hello: פועל") : L.T("Windows Hello: כבוי"), 13.5, false, 0.7); sp.Children.Add(t2);
        var wp = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        var b1 = UI.Btn(rd, L.T("שנה סיסמה"), accent, Colors.White); b1.Margin = new Thickness(0, 6, 8, 0); b1.Click += (s, e) => { ChangePassword(owner, f); changed(false); };
        wp.Children.Add(b1);
        if (HelloOffered() || LockedVault.HelloOn(f.id))
        {
            var b2 = UI.Btn(rd, LockedVault.HelloOn(f.id) ? L.T("כבה פתיחה עם Windows Hello") : L.T("הפעל פתיחה עם Windows Hello"), Color.FromArgb(0x2E, 255, 255, 255), Colors.White);
            b2.Margin = new Thickness(0, 6, 8, 0); b2.Click += (s, e) => { ToggleHello(owner, f); changed(false); }; wp.Children.Add(b2);
        }
        var b3 = UI.Btn(rd, L.T("הסר נעילה"), Color.FromArgb(0x30, 0xFF, 0x45, 0x3A), Color.FromRgb(0xFF, 0x7A, 0x70)); b3.Margin = new Thickness(0, 6, 8, 0);
        b3.Click += (s, e) => { if (RemoveLock(owner, f)) changed(true); };
        wp.Children.Add(b3);
        sp.Children.Add(wp);
        box.Child = sp;
        return box;
    }
}
