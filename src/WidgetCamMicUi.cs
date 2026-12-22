using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

partial class ManagerWindow
{
    FrameworkElement CamMicOptions(WCfg w)
    {
        var how = new Border { Tag = "toggle", Width = 0 };
        var open = new WrapPanel();
        var b1 = SmallBtn(L.T("הגדרות פרטיות של המצלמה"), true, () => PrivacyUse.OpenSettings("webcam")); b1.Margin = new Thickness(0, 0, 8, 6); open.Children.Add(b1);
        var b2 = SmallBtn(L.T("הגדרות פרטיות של המיקרופון"), false, () => PrivacyUse.OpenSettings("microphone")); b2.Margin = new Thickness(0, 0, 8, 6); open.Children.Add(b2);
        return Card(
            SRow(L.T("השתקת המיקרופון"), L.T("לחיצה על כפתור המיקרופון בווידג'ט משתיקה או מחזירה את המיקרופון של Windows, בכל האפליקציות."), how, false),
            SRow(L.T("מה בשימוש עכשיו"), L.T("הווידג'ט מראה איזו אפליקציה משתמשת עכשיו במצלמה או במיקרופון, לפי הרישום של Windows. הוא רק קורא את המידע ולא מפעיל את המצלמה או את המיקרופון."), new Border { Tag = "toggle", Width = 0 }, false),
            SRow(L.T("כיבוי המצלמה"), L.T("את המצלמה מכבים בהגדרות הפרטיות של Windows. אפשר לפתוח אותן מכאן:"), open, true));
    }
}
