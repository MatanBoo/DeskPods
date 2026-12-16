using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// v0.14.0 calendar: holidays of Judaism, Christianity and Islam, well-known international days, and the user's own days.
// Everything is computed on this PC (no network): Hebrew calendar for the Jewish dates (with Israel's moving rules for
// Independence / Memorial / Holocaust Remembrance Day and Tisha B'Av), Umm al-Qura for the Islamic dates (the tabular Hijri
// calendar outside its range; real dates can move by a day with the moon sighting), Western + Orthodox Easter by the computus.
public class MyDay
{
    public string id { get; set; }
    public string name { get; set; }
    public int day { get; set; }
    public int month { get; set; }
    public int year { get; set; }      // only used when yearly is false
    public bool yearly { get; set; }
    public MyDay() { id = ""; name = ""; yearly = true; }
    public MyDay Copy() { return (MyDay)MemberwiseClone(); }
}

class CalEvent { public DateTime Date; public string Id, Group, Name; }

class HolidayDef { public string Id, Group, He; public Func<int, IEnumerable<DateTime>> In; }

static class Holidays
{
    public static readonly string[] Groups = { "jewish", "christian", "islamic", "intl", "mine" };
    public const string DefaultGroups = "mine";   // nothing changes for a calendar that was set up before (my days are empty until the user adds one)
    public const int MaxMyDays = 200;
    public static string GroupName(string g)
    {
        switch (g)
        {
            case "jewish": return L.T("יהדות");
            case "christian": return L.T("נצרות");
            case "islamic": return L.T("אסלאם");
            case "intl": return L.T("ימים בין־לאומיים");
            default: return L.T("הימים שלי");
        }
    }
    public static List<string> GroupsOn(WCfg c)
    {
        string s = c == null || c.holidays == null ? DefaultGroups : c.holidays;
        var on = s.Split(',').Select(x => x.Trim()).ToList();
        return Groups.Where(on.Contains).ToList();
    }
    public static string WithGroup(WCfg c, string g, bool on)
    {
        var l = GroupsOn(c); l.Remove(g); if (on) l.Add(g);
        return string.Join(",", Groups.Where(l.Contains));
    }
    public static bool Hidden(WCfg c, string id) { return c != null && c.holidayOff != null && c.holidayOff.Contains(id); }

    // ---- date rules
    static readonly HebrewCalendar hc = new HebrewCalendar();
    static DateTime? Heb(int hy, int month, int day) { try { return hc.ToDateTime(hy, month, day, 0, 0, 0, 0); } catch { return null; } }
    // .NET numbers the Hebrew months from Tishrei = 1; from Nisan (7) on they move one place in a leap year (Adar I + Adar II)
    static int Mo(int hy, int m) { return m >= 7 && hc.IsLeapYear(hy) ? m + 1 : m; }
    static IEnumerable<DateTime> Jw(int gy, Func<int, DateTime?> f)
    {
        var r = new List<DateTime>();
        foreach (var hy in new[] { gy + 3760, gy + 3761 }) { DateTime? d = null; try { d = f(hy); } catch { } if (d.HasValue && d.Value.Year == gy) r.Add(d.Value); }
        return r;
    }
    // Israel: 5 Iyar on a Friday / Saturday moves back to Thursday, on a Monday on to Tuesday (Memorial Day is always the day before)
    static DateTime? Atzmaut(int hy)
    {
        var d = Heb(hy, Mo(hy, 8), 5); if (!d.HasValue) return null;
        var w = d.Value.DayOfWeek;
        if (w == DayOfWeek.Friday) return d.Value.AddDays(-1);
        if (w == DayOfWeek.Saturday) return d.Value.AddDays(-2);
        if (w == DayOfWeek.Monday) return d.Value.AddDays(1);
        return d;
    }
    // 27 Nisan: on a Friday back to Thursday, on a Sunday on to Monday
    static DateTime? Shoah(int hy)
    {
        var d = Heb(hy, Mo(hy, 7), 27); if (!d.HasValue) return null;
        if (d.Value.DayOfWeek == DayOfWeek.Friday) return d.Value.AddDays(-1);
        if (d.Value.DayOfWeek == DayOfWeek.Sunday) return d.Value.AddDays(1);
        return d;
    }
    static readonly Calendar uq = new UmAlQuraCalendar(), hj = new HijriCalendar();
    static IEnumerable<DateTime> Is(int gy, int m, int d)
    {
        var r = new List<DateTime>();
        Calendar cal = gy >= 1901 && gy <= 2076 ? uq : hj;
        try
        {
            int y1 = cal.GetYear(new DateTime(gy, 1, 1)), y2 = cal.GetYear(new DateTime(gy, 12, 31));
            for (int hy = y1; hy <= y2; hy++) { try { var x = cal.ToDateTime(hy, m, d, 0, 0, 0, 0); if (x.Year == gy) r.Add(x); } catch { } }
        }
        catch { }
        return r;
    }
    public static DateTime Easter(int y)
    {
        int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
        return new DateTime(y, (h + l - 7 * m + 114) / 31, ((h + l - 7 * m + 114) % 31) + 1);
    }
    public static DateTime OrthodoxEaster(int y)
    {
        int a = y % 4, b = y % 7, c = y % 19, d = (19 * c + 15) % 30, e = (2 * a + 4 * b - d + 34) % 7;
        var julian = new DateTime(y, (d + e + 114) / 31, ((d + e + 114) % 31) + 1);
        return julian.AddDays(y / 100 - y / 400 - 2);   // Julian -> Gregorian (13 days in 1900-2099)
    }
    static DateTime NthDow(int y, int m, DayOfWeek w, int n) { var d = new DateTime(y, m, 1); while (d.DayOfWeek != w) d = d.AddDays(1); return d.AddDays(7 * (n - 1)); }
    static IEnumerable<DateTime> Fixed(int y, int m, int d) { return new[] { new DateTime(y, m, d) }; }
    static IEnumerable<DateTime> One(DateTime d) { return new[] { d }; }
    static HolidayDef D(string id, string g, string he, Func<int, IEnumerable<DateTime>> f) { return new HolidayDef { Id = id, Group = g, He = he, In = f }; }

    public static readonly List<HolidayDef> All = new List<HolidayDef>
    {
        D("jw.roshhashana", "jewish", "ראש השנה", y => Jw(y, hy => Heb(hy, 1, 1))),
        D("jw.yomkippur", "jewish", "יום כיפור", y => Jw(y, hy => Heb(hy, 1, 10))),
        D("jw.sukkot", "jewish", "סוכות", y => Jw(y, hy => Heb(hy, 1, 15))),
        D("jw.simchat", "jewish", "שמחת תורה", y => Jw(y, hy => Heb(hy, 1, 22))),
        D("jw.hanukkah", "jewish", "חנוכה", y => Jw(y, hy => Heb(hy, 3, 25))),
        D("jw.tubishvat", "jewish", "ט״ו בשבט", y => Jw(y, hy => Heb(hy, 5, 15))),
        D("jw.purim", "jewish", "פורים", y => Jw(y, hy => Heb(hy, hc.IsLeapYear(hy) ? 7 : 6, 14))),
        D("jw.pesach", "jewish", "פסח", y => Jw(y, hy => Heb(hy, Mo(hy, 7), 15))),
        D("jw.shoah", "jewish", "יום השואה", y => Jw(y, Shoah)),
        D("jw.zikaron", "jewish", "יום הזיכרון", y => Jw(y, hy => { var a = Atzmaut(hy); return a.HasValue ? a.Value.AddDays(-1) : (DateTime?)null; })),
        D("jw.atzmaut", "jewish", "יום העצמאות", y => Jw(y, Atzmaut)),
        D("jw.lagbaomer", "jewish", "ל״ג בעומר", y => Jw(y, hy => Heb(hy, Mo(hy, 8), 18))),
        D("jw.yerushalayim", "jewish", "יום ירושלים", y => Jw(y, hy => Heb(hy, Mo(hy, 8), 28))),
        D("jw.shavuot", "jewish", "שבועות", y => Jw(y, hy => Heb(hy, Mo(hy, 9), 6))),
        D("jw.tishabeav", "jewish", "תשעה באב", y => Jw(y, hy => { var d = Heb(hy, Mo(hy, 11), 9); return d.HasValue && d.Value.DayOfWeek == DayOfWeek.Saturday ? d.Value.AddDays(1) : d; })),
        D("ch.epiphany", "christian", "חג ההתגלות", y => Fixed(y, 1, 6)),
        D("ch.orthochristmas", "christian", "חג המולד האורתודוקסי", y => Fixed(y, 1, 7)),
        D("ch.ashwed", "christian", "יום רביעי של האפר", y => One(Easter(y).AddDays(-46))),
        D("ch.palm", "christian", "יום ראשון של הדקלים", y => One(Easter(y).AddDays(-7))),
        D("ch.goodfriday", "christian", "יום שישי הטוב", y => One(Easter(y).AddDays(-2))),
        D("ch.easter", "christian", "פסחא", y => One(Easter(y))),
        D("ch.orthoeaster", "christian", "פסחא האורתודוקסית", y => One(OrthodoxEaster(y))),
        D("ch.ascension", "christian", "חג העלייה", y => One(Easter(y).AddDays(39))),
        D("ch.pentecost", "christian", "חג השבועות הנוצרי (פנטקוסט)", y => One(Easter(y).AddDays(49))),
        D("ch.allsaints", "christian", "יום כל הקדושים", y => Fixed(y, 11, 1)),
        D("ch.christmaseve", "christian", "ערב חג המולד", y => Fixed(y, 12, 24)),
        D("ch.christmas", "christian", "חג המולד", y => Fixed(y, 12, 25)),
        D("is.newyear", "islamic", "ראש השנה ההג'רית", y => Is(y, 1, 1)),
        D("is.ashura", "islamic", "עשוראא", y => Is(y, 1, 10)),
        D("is.mawlid", "islamic", "מולד הנביא", y => Is(y, 3, 12)),
        D("is.isra", "islamic", "אל-אסראא ואל-מעראג'", y => Is(y, 7, 27)),
        D("is.ramadan", "islamic", "תחילת הרמדאן", y => Is(y, 9, 1)),
        D("is.qadr", "islamic", "לילת אל-קדר", y => Is(y, 9, 27)),
        D("is.fitr", "islamic", "עיד אל-פיטר", y => Is(y, 10, 1)),
        D("is.arafah", "islamic", "יום ערפה", y => Is(y, 12, 9)),
        D("is.adha", "islamic", "עיד אל-אדחא", y => Is(y, 12, 10)),
        D("in.newyear", "intl", "ראש השנה האזרחית", y => Fixed(y, 1, 1)),
        D("in.valentine", "intl", "יום האהבה (ולנטיין)", y => Fixed(y, 2, 14)),
        D("in.women", "intl", "יום האישה הבין־לאומי", y => Fixed(y, 3, 8)),
        D("in.pi", "intl", "יום הפאי (π)", y => Fixed(y, 3, 14)),
        D("in.patrick", "intl", "יום פטריק הקדוש", y => Fixed(y, 3, 17)),
        D("in.fools", "intl", "אחד באפריל", y => Fixed(y, 4, 1)),
        D("in.earth", "intl", "יום כדור הארץ", y => Fixed(y, 4, 22)),
        D("in.mother", "intl", "יום האם", y => One(NthDow(y, 5, DayOfWeek.Sunday, 2))),
        D("in.children", "intl", "יום הילד הבין־לאומי", y => Fixed(y, 6, 1)),
        D("in.environment", "intl", "יום איכות הסביבה העולמי", y => Fixed(y, 6, 5)),
        D("in.father", "intl", "יום האב", y => One(NthDow(y, 6, DayOfWeek.Sunday, 3))),
        D("in.chocolate", "intl", "יום השוקולד העולמי", y => Fixed(y, 7, 7)),
        D("in.friendship", "intl", "יום החברות הבין־לאומי", y => Fixed(y, 7, 30)),
        D("in.beer", "intl", "יום הבירה הבין־לאומי", y => One(NthDow(y, 8, DayOfWeek.Friday, 1))),
        D("in.peace", "intl", "יום השלום הבין־לאומי", y => Fixed(y, 9, 21)),
        D("in.coffee", "intl", "יום הקפה הבין־לאומי", y => Fixed(y, 10, 1)),
        D("in.halloween", "intl", "האלווין", y => Fixed(y, 10, 31)),
        D("in.nye", "intl", "ערב השנה החדשה (סילבסטר)", y => Fixed(y, 12, 31)),
    };
    public static HolidayDef Def(string id) { return All.FirstOrDefault(h => h.Id == id); }
    public static List<DateTime> Dates(string id, int year)
    {
        var h = Def(id); if (h == null || year < 1 || year > 9998) return new List<DateTime>();
        try { return h.In(year).ToList(); } catch { return new List<DateTime>(); }
    }

    // ---- the user's own days
    public static bool ValidDay(int day, int month, int year, bool yearly)
    {
        if (month < 1 || month > 12 || day < 1) return false;
        if (!yearly && (year < 1900 || year > 2200)) return false;
        return day <= DateTime.DaysInMonth(yearly ? 2024 : year, month);   // a yearly day may be 29 February
    }
    public static DateTime? MyDate(MyDay m, int y)
    {
        if (m == null || y < 1 || y > 9998 || !ValidDay(m.day, m.month, m.year, m.yearly)) return null;
        if (!m.yearly) return m.year == y ? new DateTime(y, m.month, m.day) : (DateTime?)null;
        return new DateTime(y, m.month, Math.Min(m.day, DateTime.DaysInMonth(y, m.month)));   // 29 February -> 28 February in other years
    }
    public static List<MyDay> Sorted(IEnumerable<MyDay> l)
    {
        return (l ?? new MyDay[0]).Where(x => x != null).OrderBy(x => x.yearly ? 0 : x.year).ThenBy(x => x.month).ThenBy(x => x.day).ThenBy(x => x.name).Take(MaxMyDays).ToList();
    }

    // every chosen holiday / own day from 'from' to 'to' (dates, inclusive), by date then group
    public static List<CalEvent> Between(DateTime from, DateTime to, WCfg c)
    {
        var r = new List<CalEvent>(); from = from.Date; to = to.Date; if (to < from) return r;
        var on = GroupsOn(c);
        for (int y = from.Year; y <= to.Year; y++)
        {
            foreach (var h in All)
            {
                if (!on.Contains(h.Group) || Hidden(c, h.Id)) continue;
                foreach (var d in Dates(h.Id, y)) if (d >= from && d <= to) r.Add(new CalEvent { Date = d, Id = h.Id, Group = h.Group, Name = L.T(h.He) });
            }
            if (on.Contains("mine") && c != null && c.myDays != null)
                foreach (var m in c.myDays) { var d = MyDate(m, y); if (d.HasValue && d.Value >= from && d.Value <= to) r.Add(new CalEvent { Date = d.Value, Id = "mine:" + m.id, Group = "mine", Name = m.name ?? "" }); }
        }
        return r.OrderBy(x => x.Date).ThenBy(x => Array.IndexOf(Groups, x.Group)).ToList();
    }
}
