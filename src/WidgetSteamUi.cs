using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

partial class ManagerWindow
{
    FrameworkElement SteamOptions(WCfg w)
    {
        var on = SteamWidget.On(w); var rows = new List<FrameworkElement>();
        string[] descs = {
            L.T("המשחקים ששיחקת בהם לאחרונה, עם תמונה וכפתור הפעלה."),
            L.T("כמה זמן שיחקת בסך הכול, ובאילו משחקים הכי הרבה."),
            L.T("ההישגים האחרונים שפתחת, מהקבצים ש-Steam שומר במחשב."),
            L.T("מי מהחברים מחובר ומה הוא משחק, מדף החברים הציבורי שלך ב-Steam. בלי סיסמה ובלי מפתח. דורש אינטרנט ורשימת חברים ציבורית; מתעדכן כל 3 דקות."),
            L.T("משחקים מרשימת המשאלות שלך שנמצאים עכשיו במבצע. דורש אינטרנט ורשימת משאלות ציבורית.") };
        for (int i = 0; i < SteamWidget.Parts.Length; i++)
        {
            string p = SteamWidget.Parts[i];
            var tg = Toggle(on.Contains(p), v => Wupd("steam", x => { var s = SteamWidget.On(x); if (v) s.Add(p); else s.Remove(p); x.parts = string.Join(",", SteamWidget.Parts.Where(s.Contains)); }, false)); tg.Tag = "toggle";
            rows.Add(SRow(SteamWidget.PartName(p), descs[i], tg, false));
        }
        rows.Add(SRow(L.T("איך זה עובד"), L.T("המשחקים, זמני המשחק וההישגים נקראים מהקבצים ש-Steam שומר במחשב. הווידג'ט לא מתחבר לחשבון שלך ולא מבקש סיסמה. אפשר להדליק ולכבות כל חלק גם מהווידג'ט עצמו, בכפתור ⋯."), new Border { Tag = "toggle", Width = 0 }, true));
        return Card(rows.ToArray());
    }
}
