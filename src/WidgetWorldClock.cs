using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

// v0.13.2 world clocks: the user picks which cities to show (add / remove / reorder from a searchable list); names in all 9 languages
static class WorldCities
{
    public class City { public string Id, Tz; public string[] Names; public City(string id, string tz, string[] n) { Id = id; Tz = tz; Names = n; } }
    public static readonly string[] Default = { "tel-aviv", "new-york", "tokyo" };
    public const int Max = 8;
    // names: he, en, ru, ar, es, fr, de, pt, zh (the order of L.Codes)
    public static readonly City[] All = {
        new City("tel-aviv", "Israel Standard Time", new[] { "תל אביב", "Tel Aviv", "Тель-Авив", "تل أبيب", "Tel Aviv", "Tel Aviv", "Tel Aviv", "Tel Aviv", "特拉维夫" }),
        new City("jerusalem", "Israel Standard Time", new[] { "ירושלים", "Jerusalem", "Иерусалим", "القدس", "Jerusalén", "Jérusalem", "Jerusalem", "Jerusalém", "耶路撒冷" }),
        new City("new-york", "Eastern Standard Time", new[] { "ניו יורק", "New York", "Нью-Йорк", "نيويورك", "Nueva York", "New York", "New York", "Nova York", "纽约" }),
        new City("tokyo", "Tokyo Standard Time", new[] { "טוקיו", "Tokyo", "Токио", "طوكيو", "Tokio", "Tokyo", "Tokio", "Tóquio", "东京" }),
        new City("london", "GMT Standard Time", new[] { "לונדון", "London", "Лондон", "لندن", "Londres", "Londres", "London", "Londres", "伦敦" }),
        new City("paris", "Romance Standard Time", new[] { "פריז", "Paris", "Париж", "باريس", "París", "Paris", "Paris", "Paris", "巴黎" }),
        new City("berlin", "W. Europe Standard Time", new[] { "ברלין", "Berlin", "Берлин", "برلين", "Berlín", "Berlin", "Berlin", "Berlim", "柏林" }),
        new City("rome", "W. Europe Standard Time", new[] { "רומא", "Rome", "Рим", "روما", "Roma", "Rome", "Rom", "Roma", "罗马" }),
        new City("madrid", "Romance Standard Time", new[] { "מדריד", "Madrid", "Мадрид", "مدريد", "Madrid", "Madrid", "Madrid", "Madri", "马德里" }),
        new City("athens", "GTB Standard Time", new[] { "אתונה", "Athens", "Афины", "أثينا", "Atenas", "Athènes", "Athen", "Atenas", "雅典" }),
        new City("kyiv", "FLE Standard Time", new[] { "קייב", "Kyiv", "Киев", "كييف", "Kiev", "Kyiv", "Kyjiw", "Kiev", "基辅" }),
        new City("moscow", "Russian Standard Time", new[] { "מוסקבה", "Moscow", "Москва", "موسكو", "Moscú", "Moscou", "Moskau", "Moscou", "莫斯科" }),
        new City("istanbul", "Turkey Standard Time", new[] { "איסטנבול", "Istanbul", "Стамбул", "إسطنبول", "Estambul", "Istanbul", "Istanbul", "Istambul", "伊斯坦布尔" }),
        new City("cairo", "Egypt Standard Time", new[] { "קהיר", "Cairo", "Каир", "القاهرة", "El Cairo", "Le Caire", "Kairo", "Cairo", "开罗" }),
        new City("dubai", "Arabian Standard Time", new[] { "דובאי", "Dubai", "Дубай", "دبي", "Dubái", "Dubaï", "Dubai", "Dubai", "迪拜" }),
        new City("johannesburg", "South Africa Standard Time", new[] { "יוהנסבורג", "Johannesburg", "Йоханнесбург", "جوهانسبرغ", "Johannesburgo", "Johannesburg", "Johannesburg", "Joanesburgo", "约翰内斯堡" }),
        new City("mumbai", "India Standard Time", new[] { "מומבאי", "Mumbai", "Мумбаи", "مومباي", "Bombay", "Bombay", "Mumbai", "Mumbai", "孟买" }),
        new City("bangkok", "SE Asia Standard Time", new[] { "בנגקוק", "Bangkok", "Бангкок", "بانكوك", "Bangkok", "Bangkok", "Bangkok", "Bangcoc", "曼谷" }),
        new City("singapore", "Singapore Standard Time", new[] { "סינגפור", "Singapore", "Сингапур", "سنغافورة", "Singapur", "Singapour", "Singapur", "Singapura", "新加坡" }),
        new City("beijing", "China Standard Time", new[] { "בייג'ינג", "Beijing", "Пекин", "بكين", "Pekín", "Pékin", "Peking", "Pequim", "北京" }),
        new City("hong-kong", "China Standard Time", new[] { "הונג קונג", "Hong Kong", "Гонконг", "هونغ كونغ", "Hong Kong", "Hong Kong", "Hongkong", "Hong Kong", "香港" }),
        new City("seoul", "Korea Standard Time", new[] { "סיאול", "Seoul", "Сеул", "سيول", "Seúl", "Séoul", "Seoul", "Seul", "首尔" }),
        new City("sydney", "AUS Eastern Standard Time", new[] { "סידני", "Sydney", "Сидней", "سيدني", "Sídney", "Sydney", "Sydney", "Sydney", "悉尼" }),
        new City("auckland", "New Zealand Standard Time", new[] { "אוקלנד", "Auckland", "Окленд", "أوكلاند", "Auckland", "Auckland", "Auckland", "Auckland", "奥克兰" }),
        new City("honolulu", "Hawaiian Standard Time", new[] { "הונולולו", "Honolulu", "Гонолулу", "هونولولو", "Honolulu", "Honolulu", "Honolulu", "Honolulu", "檀香山" }),
        new City("los-angeles", "Pacific Standard Time", new[] { "לוס אנג'לס", "Los Angeles", "Лос-Анджелес", "لوس أنجلوس", "Los Ángeles", "Los Angeles", "Los Angeles", "Los Angeles", "洛杉矶" }),
        new City("chicago", "Central Standard Time", new[] { "שיקגו", "Chicago", "Чикаго", "شيكاغو", "Chicago", "Chicago", "Chicago", "Chicago", "芝加哥" }),
        new City("toronto", "Eastern Standard Time", new[] { "טורונטו", "Toronto", "Торонто", "تورونتو", "Toronto", "Toronto", "Toronto", "Toronto", "多伦多" }),
        new City("mexico-city", "Central Standard Time (Mexico)", new[] { "מקסיקו סיטי", "Mexico City", "Мехико", "مكسيكو سيتي", "Ciudad de México", "Mexico", "Mexiko-Stadt", "Cidade do México", "墨西哥城" }),
        new City("sao-paulo", "E. South America Standard Time", new[] { "סאו פאולו", "São Paulo", "Сан-Паулу", "ساو باولو", "São Paulo", "São Paulo", "São Paulo", "São Paulo", "圣保罗" }),
        new City("buenos-aires", "Argentina Standard Time", new[] { "בואנוס איירס", "Buenos Aires", "Буэнос-Айрес", "بوينس آيرس", "Buenos Aires", "Buenos Aires", "Buenos Aires", "Buenos Aires", "布宜诺斯艾利斯" }),
        new City("utc", "UTC", new[] { "UTC", "UTC", "UTC", "UTC", "UTC", "UTC", "UTC", "UTC", "UTC" }),
    };
    public static City Get(string id) { return All.FirstOrDefault(c => c.Id == id); }
    public static string Name(City c) { int i = Array.IndexOf(L.Codes, L.Code); return c.Names[i < 0 ? 1 : i]; }
    public static string Name(string id) { var c = Get(id); return c == null ? id : Name(c); }
    // pure (tested): keeps known ids, no duplicates, at most Max; an empty list falls back to the default set
    public static List<string> Fix(List<string> ids)
    {
        var r = (ids ?? new List<string>()).Where(x => Get(x) != null).Distinct().Take(Max).ToList();
        return r.Count == 0 && ids == null ? Default.ToList() : r;
    }
    // search in every language (and the id), case- and accent-insensitive, best match first
    public static List<City> Search(string q)
    {
        q = (q ?? "").Trim(); if (q == "") return All.ToList();
        var ci = CultureInfo.InvariantCulture.CompareInfo; var opt = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        return All.Select(c => new { c, s = c.Names.Concat(new[] { c.Id.Replace('-', ' ') }).Select(n => ci.IsPrefix(n, q, opt) ? 2 : ci.IndexOf(n, q, opt) >= 0 ? 1 : 0).Max() })
            .Where(x => x.s > 0).OrderByDescending(x => x.s).ThenBy(x => Name(x.c), StringComparer.CurrentCultureIgnoreCase).Select(x => x.c).ToList();
    }
    public static DateTime TimeIn(string id, DateTime utc)
    {
        var c = Get(id); if (c == null) return utc;
        try { return TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById(c.Tz)); } catch { return utc; }
    }
    public static List<string> Move(List<string> ids, string id, int dir)
    {
        var r = ids.ToList(); int i = r.IndexOf(id), j = i + dir; if (i < 0 || j < 0 || j >= r.Count) return r;
        r[i] = r[j]; r[j] = id; return r;
    }
}

class WorldClockWidget : DeskCard
{
    readonly DispatcherTimer t; string drawn;
    public WorldClockWidget(WCfg c) : base("worldclock", c)
    {
        t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(15) }; t.Tick += (s, e) => { if (drawn != null && drawn == ClockKey()) return; Build(); }; t.Start();
    }
    public override void Stop() { t.Stop(); }
    protected override void OnBodyClick() { }
    // hours and minutes only: three of every four 15 s ticks would draw the same card
    string ClockKey()
    {
        var ids = WorldCities.Fix(C.cities); var utc = DateTime.UtcNow; var local = DateTime.Now;
        string k = (C.orient ?? "") + "|" + C.h24 + "|" + (L.Code ?? "") + "|" + local.Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        foreach (var id in ids) { var tm = WorldCities.TimeIn(id, utc); k += "|" + id + tm.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture) + (tm.Date - local.Date).Days; }
        return k;
    }
    protected override void Build()
    {
        drawn = ClockKey();
        var ids = WorldCities.Fix(C.cities); var utc = DateTime.UtcNow; var local = DateTime.Now; bool h = C.orient == "h";
        var root = new StackPanel();
        var hd = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        hd.Children.Add(Icon("\uE12B", 14, 0.7)); var ht = T(L.T("שעונים בעולם"), 12.5, true, 0.7); ht.Margin = new Thickness(6, 0, 0, 0); hd.Children.Add(ht); root.Children.Add(hd);
        var list = new WrapPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical };
        if (ids.Count == 0) list.Children.Add(T(L.T("לא נבחרו ערים. בחר ערים בהגדרות הווידג'ט."), 13, false, 0.6));
        foreach (var id in ids)
        {
            var tm = WorldCities.TimeIn(id, utc); int dd = (tm.Date - local.Date).Days;
            var g = new Grid { Width = 220, Margin = h ? new Thickness(0, 0, 16, 6) : new Thickness(0, 0, 0, 6) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var nm = new StackPanel(); nm.Children.Add(T(WorldCities.Name(id), 14, true, 0.95));
            string sub = tm.ToString("ddd", WCulture.Get()) + (dd > 0 ? " · +1" : dd < 0 ? " · −1" : ""); nm.Children.Add(T(sub, 11.5, false, 0.55)); g.Children.Add(nm);
            var tt = T(tm.ToString(C.h24 ? "HH:mm" : "h:mm tt", CultureInfo.InvariantCulture), 22, false, 1); tt.FontWeight = FontWeights.Light; tt.FlowDirection = FlowDirection.LeftToRight; tt.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(tt, 1); g.Children.Add(tt);
            list.Children.Add(g);
        }
        root.Children.Add(list); Card.Child = root;
    }
}
