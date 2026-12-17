using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// v0.14.0: the "Options" card of each new widget in the DeskPods window
partial class ManagerWindow
{
    TextBox V14Box(string text, string tag, double width, bool multi)
    {
        var tb = new TextBox { Text = text ?? "", FontSize = 14, Padding = new Thickness(10, 7, 10, 7), Width = width, Tag = tag, FlowDirection = L.Flow };
        if (multi) { tb.AcceptsReturn = true; tb.TextWrapping = TextWrapping.Wrap; tb.MinHeight = 110; tb.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; }
        return tb;
    }
    FrameworkElement HowRow(string text, bool last) { return SRow(L.T("איך זה עובד"), text, new Border { Tag = "toggle", Width = 0 }, last); }
    FrameworkElement BoxWithSave(TextBox tb, Action save)
    {
        var sp = new StackPanel();
        sp.Children.Add(tb);
        var b = SmallBtn(L.T("שמור"), true, save); b.HorizontalAlignment = HorizontalAlignment.Left; sp.Children.Add(b);
        return sp;
    }
    FrameworkElement V14Options(string k, WCfg w)
    {
        switch (k)
        {
            case "ping":
            {
                string[] hosts = { "1.1.1.1", "8.8.8.8", "google.com" };
                string cur = NetProbe.HostRx.IsMatch(w.host ?? "") ? w.host : PingWidget.DefaultHost;
                var tb = V14Box(cur, "ping-host", 260, false); tb.FlowDirection = FlowDirection.LeftToRight;
                return Card(
                    SRow(L.T("לאן לשלוח פינג"), L.T("כל כמה שניות נשלח פינג קטן לכתובת הזאת, והווידג'ט מראה כמה זמן לקחה התשובה."), Segmented(hosts, Array.IndexOf(hosts, cur), i => Wupd(k, x => x.host = hosts[i], true)), false),
                    SRow(L.T("כתובת אחרת"), L.T("שם אתר או כתובת IP."), BoxWithSave(tb, () => { string h = tb.Text.Trim(); if (NetProbe.HostRx.IsMatch(h)) Wupd(k, x => x.host = h, true); }), false),
                    HowRow(L.T("מהירות ההורדה וההעלאה נמדדת לפי התעבורה של כרטיס הרשת במחשב. שם רשת ה-Wi-Fi לא נקרא."), true));
            }
            case "downloads":
            {
                int[] rows = { 3, 5, 8 };
                return Card(
                    SRow(L.T("כמה קבצים להציג"), null, Segmented(rows.Select(x => x.ToString()).ToArray(), Math.Max(0, Array.IndexOf(rows, w.rows)), i => Wupd(k, x => x.rows = rows[i], false)), false),
                    HowRow(L.T("הווידג'ט מציג את הקבצים החדשים בתיקיית ההורדות של Windows. לחיצה על קובץ מראה אותו בתיקייה, והוא אף פעם לא מריץ אותו."), true));
            }
            case "battery":
                return Card(HowRow(L.T("Windows מראה סוללה של מכשירי Bluetooth ושלטי Xbox שמדווחים עליה. עכברים ואוזניות עם מקלט USB משלהם בדרך כלל לא מדווחים."), true));
            case "capture":
            {
                var open = SmallBtn(L.T("פתח את תיקיית צילומי המסך"), false, () => { try { System.IO.Directory.CreateDirectory(ScreenCap.ShotsDir()); DlFolder.OpenDir(ScreenCap.ShotsDir()); } catch { } });
                return Card(
                    HowRow(L.T("צלם מסך שומר את כל המסך בתיקיית התמונות > צילומי מסך. בחר אזור והקלט פותחים את כלי החיתוך של Windows."), false),
                    SRow(L.T("איפה הקבצים נשמרים"), ScreenCap.ShotsDir(), open, true));
            }
            case "alerts":
            {
                var tb = V14Box(w.areas, "alerts-areas", 360, true);
                var snd = Toggle(!w.mute, v => Wupd(k, x => x.mute = !v, false)); snd.Tag = "toggle";
                string chosen = AlertDir.Canon(w.alertSource);
                var det = AlertDir.Resolve("auto", false);
                var detLbl = UI.Lbl(string.Format(L.T("זוהה עכשיו: {0}"), det == null ? "" : det.Line()), 12.5, false, 0.65);
                if (AlertDir.TestCountry == null && Oref.TestFetch == null && AlertDir.TestGet == null)
                    WNet.Async(Dispatcher, () => { var s = AlertDir.Resolve("auto", true); return s == null ? "" : s.Line(); }, line => { detLbl.Text = string.Format(L.T("זוהה עכשיו: {0}"), line); }, ex => { });
                var autoRow = new StackPanel();
                autoRow.Children.Add(SmallBtn(L.T("אוטומטי לפי המיקום"), chosen == "auto", () => Wupd(k, x => x.alertSource = "auto", true)));
                autoRow.Children.Add(detLbl);
                var search = V14Box("", "alerts-src", 260, false);
                var list = new WrapPanel();
                var sc = new ScrollViewer { MaxHeight = 220, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = list };
                Action fill = () =>
                {
                    list.Children.Clear();
                    string q = (search.Text ?? "").Trim();
                    var items = new List<AlertSource>();
                    foreach (var s in AlertDir.All) if (s.Code != "GLOBAL") items.Add(s);
                    items.Sort((a, b) => string.Compare(a.NameEn, b.NameEn, StringComparison.OrdinalIgnoreCase));
                    var world = AlertDir.Find("GLOBAL"); if (world != null) items.Add(world);
                    int n = 0;
                    foreach (var s in items)
                    {
                        if (q.Length > 0)
                        {
                            bool hit = (s.Code != null && s.Code.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                                || (s.NameEn != null && s.NameEn.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                                || (s.NameHe != null && s.NameHe.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                                || (s.Agency != null && s.Agency.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
                            if (!hit) continue;
                        }
                        var src = s;
                        list.Children.Add(SmallBtn(src.PlaceName() + " · " + src.AgencyName(), chosen == src.Code, () => Wupd(k, x => x.alertSource = src.Code, true)));
                        n++;
                    }
                    if (n == 0) list.Children.Add(UI.Lbl(L.T("לא נמצאו תוצאות"), 12.5, false, 0.6));
                };
                search.TextChanged += (s, e) => fill();
                fill();
                var box = new StackPanel(); box.Children.Add(search); box.Children.Add(sc);
                return Card(
                    SRow(L.T("מקור ההתרעות"), L.T("אוטומטי לפי המיקום"), autoRow, false),
                    SRow(L.T("חפש מדינה"), null, box, false),
                    SRow(L.T("האזורים שלך"), L.T("שמות אזורים או מילים מהכותרת ומהתיאור, מופרדים בפסיק. ריק = כל ההתרעות. ההתאמה לא מבדילה בין אותיות גדולות לקטנות."), BoxWithSave(tb, () => { string a = string.Join(", ", Oref.Mine(tb.Text)); Wupd(k, x => x.areas = a, true); }), false),
                    SRow(L.T("צליל בהתרעה"), L.T("צליל קצר כשיש התרעה חדשה באזורים שלך."), snd, false),
                    HowRow(L.T("במצב אוטומטי המדינה נקבעת לפי כתובת האינטרנט, ואם זה נכשל לפי אזור Windows. אפשר לבחור מדינה אחרת בכל רגע. פיקוד העורף נבדק כל 3 שניות, ושאר המקורות כל דקה עד שלוש. המקורות רשמיים ופומביים, בלי הרשמה. זה לא מחליף אפליקציה רשמית או אזעקות."), true));
            }
            case "water":
            {
                int[] goals = { 6, 8, 10, 12 };
                return Card(
                    SRow(L.T("יעד יומי"), L.T("כמה כוסות ביום."), Segmented(goals.Select(x => x.ToString()).ToArray(), Math.Max(0, Array.IndexOf(goals, w.goal)), i => Wupd(k, x => x.goal = goals[i], false)), false),
                    SRow(L.T("אפס את היום"), L.T("הספירה מתאפסת לבד בכל חצות."), SmallBtn(L.T("אפס"), false, () => Wupd(k, x => { x.count = 0; x.day = HabitLog.Day(DateTime.Today); }, false)), true));
            }
            case "daily":
            {
                string[] sh = { "both", "word", "quote" }; string[] shl = { L.T("שניהם"), L.T("מילה"), L.T("ציטוט") };
                return Card(
                    SRow(L.T("מה להציג"), null, Segmented(shl, Math.Max(0, Array.IndexOf(sh, w.show)), i => Wupd(k, x => x.show = sh[i], false)), false),
                    HowRow(L.T("מילה באנגלית עם הסבר, וציטוט מפורסם. מתחלפים כל יום, בלי אינטרנט."), true));
            }
            case "habits":
            {
                var tb = V14Box(string.Join("\n", w.items ?? new List<string>()), "habits-list", 360, true);
                return Card(
                    SRow(L.T("ההרגלים שלך"), L.T("הרגל אחד בכל שורה, עד 8."), BoxWithSave(tb, () => { var l = HabitLog.Clean(tb.Text.Split('\n'), 8, 40); Wupd(k, x => x.items = l, true); }), false),
                    HowRow(L.T("לוחצים על הרגל בווידג'ט כדי לסמן שעשית אותו היום. הווידג'ט סופר כמה ימים ברצף."), true));
            }
            case "radio":
            {
                var res = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
                var msg = UI.Lbl("", 12.5, false, 0.6);
                var tb = V14Box("", "radio-search", 260, false);
                Action<Func<List<RadioStation>>> run = f =>
                {
                    msg.Text = L.T("מחפש…"); res.Children.Clear();
                    WNet.Async(Dispatcher, f, list =>
                    {
                        msg.Text = list.Count == 0 ? L.T("לא נמצאו תוצאות") : "";
                        foreach (var st in list) { var s2 = st; res.Children.Add(SmallBtn(st.Name + (st.Country.Length > 0 ? " (" + st.Country + ")" : ""), s2.Url == w.stationUrl, () => Wupd(k, x => { x.station = s2.Name; x.stationUrl = s2.Url; }, true))); }
                    }, ex => { msg.Text = L.T("אין חיבור לנתונים כרגע"); });
                };
                var go = SmallBtn(L.T("חפש"), true, () => { string q = tb.Text.Trim(); if (q.Length >= 2) run(() => RadioDir.Search(q)); });
                tb.KeyDown += (s, e) => { if (e.Key == Key.Enter) { string q = tb.Text.Trim(); if (q.Length >= 2) run(() => RadioDir.Search(q)); } };
                var pop = SmallBtn(L.T("פופולריות בישראל"), false, () => run(() => RadioDir.Popular("IL")));
                var row = new WrapPanel(); row.Children.Add(tb); go.Margin = new Thickness(8, 0, 0, 0); row.Children.Add(go); pop.Margin = new Thickness(8, 0, 0, 0); row.Children.Add(pop);
                var box = new StackPanel(); box.Children.Add(row); box.Children.Add(msg); box.Children.Add(res);
                return Card(
                    SRow(L.T("התחנה עכשיו"), RadioDir.OkUrl(w.stationUrl) ? w.station : L.T("לא נבחרה תחנה"), new Border { Tag = "toggle", Width = 0 }, false),
                    SRow(L.T("בחר תחנה"), L.T("חיפוש בספריית התחנות הפתוחה Radio Browser. בלי חשבון."), box, false),
                    HowRow(L.T("הרדיו מתנגן רק כשלוחצים על נגן. יש תחנות שהפורמט שלהן לא נתמך ב-Windows, ואז מופיעה הודעה."), true));
            }
            case "news":
            {
                var wp = new WrapPanel();
                foreach (var f in News.Feeds) { var ff = f; wp.Children.Add(SmallBtn(f[0], (w.feed ?? News.DefaultFeed(L.Code)) == f[1], () => Wupd(k, x => x.feed = ff[1], true))); }
                var tb = V14Box(News.OkUrl(w.feed) && !News.Feeds.Any(f => f[1] == w.feed) ? w.feed : "", "news-url", 360, false); tb.FlowDirection = FlowDirection.LeftToRight;
                int[] rows = { 3, 5, 8 };
                return Card(
                    SRow(L.T("מקור החדשות"), null, wp, false),
                    SRow(L.T("כתובת RSS משלך"), L.T("כל פיד RSS או Atom שמתחיל ב-https://"), BoxWithSave(tb, () => { string u = tb.Text.Trim(); if (News.OkUrl(u)) Wupd(k, x => x.feed = u, true); }), false),
                    SRow(L.T("כמה כותרות להציג"), null, Segmented(rows.Select(x => x.ToString()).ToArray(), Math.Max(0, Array.IndexOf(rows, w.rows)), i => Wupd(k, x => x.rows = rows[i], false)), false),
                    HowRow(L.T("הכותרות מתעדכנות כל 15 דקות. לחיצה על כותרת פותחת את הכתבה בדפדפן."), true));
            }
            case "cooking":
            {
                var tb = V14Box(string.Join("\n", Cooking.Presets(w.items).Select(p => (p.BuiltIn ? L.T(p.Name) : p.Name) + " | " + p.Min)), "cooking-list", 360, true);
                var snd = Toggle(!w.mute, v => Wupd(k, x => x.mute = !v, false)); snd.Tag = "toggle";
                var reset = SmallBtn(L.T("שחזר ברירת מחדל"), false, () => Wupd(k, x => x.items = null, true));
                var bx = BoxWithSave(tb, () => { var l = tb.Text.Split('\n').Select(Cooking.ParseLine).Where(p => p != null).Take(8).Select(Cooking.Line).ToList(); if (l.Count > 0) Wupd(k, x => x.items = l, true); });
                ((StackPanel)bx).Children.Add(reset);
                return Card(
                    SRow(L.T("המתכונים שלך"), L.T("שורה לכל מתכון: שם, ואז מספר הדקות. למשל: פסטה | 10"), bx, false),
                    SRow(L.T("צליל בסיום"), null, snd, true));
            }
            case "discord":
            {
                var tb = V14Box(w.server, "discord-server", 260, false); tb.FlowDirection = FlowDirection.LeftToRight;
                return Card(
                    SRow(L.T("מזהה השרת"), L.T("ב-Discord: הגדרות > מתקדם > מצב מפתח, ואז לחיצה ימנית על השרת > העתק מזהה שרת. ריק = בלי שרת."), BoxWithSave(tb, () => { string id = tb.Text.Trim(); if (id.Length == 0 || DiscordInfo.IdRx.IsMatch(id)) Wupd(k, x => x.server = id, true); }), false),
                    HowRow(L.T("בלי חשבון ובלי סיסמה: הווידג'ט רואה אם Discord פתוח ואם הוא משתמש במיקרופון. רשימת המחוברים מגיעה מהווידג'ט הציבורי של השרת, שמנהל השרת צריך להדליק. הסטטוס האישי שלך לא זמין בלי התחברות לחשבון, ולכן הוא לא מוצג."), true));
            }
        }
        return Card(HowRow(DescOf(k), true));
    }
}
