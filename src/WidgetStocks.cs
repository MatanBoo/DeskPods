using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

// ======================================================================= stocks, ETFs, crypto and currencies (Yahoo Finance public chart / spark / search; Coinbase spot as a crypto fallback; no keys)
class Quote
{
    public string Sym, Name, Cur, Type, Exch;
    public double Price, Prev, Pct; public long Time;   // Time = unix seconds of the last trade
    public double[] Spark = new double[0];
    public string State = "live";                       // live | delayed | closed | stale
    public int DelayMin;
    public bool IsCrypto { get { return Type == "CRYPTOCURRENCY"; } }
}
class SearchHit { public string Sym, Name, Type, Exch; }
class Series { public string Sym, Range; public long[] T = new long[0]; public double[] V = new double[0]; public Quote Q; public DateTime Got; }

static class Market
{
    static readonly Dictionary<string, Quote> quotes = new Dictionary<string, Quote>(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, Series> charts = new Dictionary<string, Series>(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<object, string[]> wants = new Dictionary<object, string[]>();
    static DispatcherTimer timer; static Dispatcher disp; static bool busy;
    public static DateTime BlockedUntil = DateTime.MinValue; static int backoff = 60;
    public static DateTime LastOk = DateTime.MinValue; public static string LastError = "";
    public static event Action Updated;
    public static int RefreshSec = 30;

    public static Quote Get(string sym) { Quote q; lock (quotes) return quotes.TryGetValue(sym ?? "", out q) ? q : null; }
    public static bool Blocked { get { return DateTime.UtcNow < BlockedUntil; } }

    // owners (desktop widget, pins, the big window) say which symbols they show; one timer fetches the union
    public static void PutDemo(Quote q) { lock (quotes) quotes[q.Sym] = q; }
    public static void Want(object owner, IEnumerable<string> syms, Dispatcher d)
    {
        if (DeskCard.Demo) return;
        disp = d; wants[owner] = syms.Where(s => !string.IsNullOrEmpty(s)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (timer == null)
        {
            timer = new DispatcherTimer(DispatcherPriority.Background, d) { Interval = TimeSpan.FromSeconds(RefreshSec) };
            timer.Tick += (s, e) => Fetch(false);
            timer.Start();
        }
        Fetch(true);
    }
    public static void Unwant(object owner) { wants.Remove(owner); if (wants.Count == 0) StopAll(); }
    public static void StopAll() { wants.Clear(); if (timer != null) { timer.Stop(); timer = null; } }
    static void Fetch(bool soon)
    {
        if (busy || disp == null) return;
        if (!soon && (GameMode.Lite)) return;                 // quiet while a game runs
        var all = wants.Values.SelectMany(x => x).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (soon) { lock (quotes) all = all.Where(s => !quotes.ContainsKey(s)).ToList(); }
        if (all.Count == 0) return;
        busy = true;
        WNet.Async(disp, () => FetchNow(all), n => { busy = false; var u = Updated; if (u != null) u(); }, ex => { busy = false; });
    }
    // runs on a pool thread
    public static int FetchNow(List<string> syms)
    {
        int got = 0;
        if (!Blocked)
        {
            for (int i = 0; i < syms.Count; i += 10)
            {
                var part = syms.Skip(i).Take(10).ToList();
                try
                {
                    string url = "https://query1.finance.yahoo.com/v7/finance/spark?symbols=" + string.Join(",", part.Select(WNet.Q)) + "&range=1d&interval=15m";
                    var list = ParseSpark(WNet.Get(url, 9000));
                    lock (quotes) foreach (var q in list) { quotes[q.Sym] = q; got++; }
                    backoff = 60; LastOk = DateTime.UtcNow; LastError = "";
                }
                catch (Exception ex) { Fail(ex); break; }
            }
        }
        // crypto fallback (Coinbase public spot price) for anything Yahoo did not give now
        foreach (var s in syms)
        {
            var q = Get(s);
            bool fresh = q != null && q.State != "stale" && (DateTime.UtcNow - LastOk).TotalSeconds < RefreshSec * 3;
            if (fresh || !(s.EndsWith("-USD") || s.EndsWith("-EUR"))) continue;
            try
            {
                var o = WJ.Parse(WNet.Get("https://api.coinbase.com/v2/prices/" + WNet.Q(s) + "/spot", 6000));
                double p = WJ.Num(WJ.At(o, "data", "amount"), double.NaN); if (double.IsNaN(p)) continue;
                var nq = q ?? new Quote { Sym = s.ToUpperInvariant(), Name = s, Cur = s.Substring(s.Length - 3), Type = "CRYPTOCURRENCY", Exch = "Coinbase", Prev = p };
                nq.Price = p; nq.Time = Unix(DateTime.UtcNow); nq.State = "live"; if (nq.Prev > 0) nq.Pct = (p - nq.Prev) / nq.Prev * 100;
                lock (quotes) quotes[nq.Sym] = nq; got++;
            }
            catch { }
        }
        return got;
    }
    static void Fail(Exception ex)
    {
        int st = WNet.Status(ex);
        LastError = st > 0 ? ("HTTP " + st) : ex.Message;
        if (st == 429 || st == 999 || st == 403) { BlockedUntil = DateTime.UtcNow.AddSeconds(backoff); backoff = Math.Min(900, backoff * 2); }
    }
    public static long Unix(DateTime utc) { return (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds; }
    public static DateTime FromUnix(long s) { return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(s); }

    // ---- parsing (pure, tested)
    public static List<Quote> ParseSpark(string json)
    {
        var r = new List<Quote>();
        foreach (var it in WJ.Arr(WJ.At(WJ.Parse(json), "spark", "result")))
        {
            var resp = WJ.At(it, "response", 0); if (resp == null) continue;
            var q = FromMeta(WJ.At(resp, "meta"), Closes(resp));
            if (q != null) r.Add(q);
        }
        return r;
    }
    static double[] Closes(object resp)
    {
        return WJ.Arr(WJ.At(resp, "indicators", "quote", 0, "close")).Where(v => v != null).Select(v => WJ.Num(v, double.NaN)).Where(v => !double.IsNaN(v)).ToArray();
    }
    public static double Div(string cur) { return cur == "ILA" || cur == "GBp" || cur == "ZAc" ? 100.0 : 1.0; }
    public static string NormCur(string cur) { return cur == "ILA" ? "ILS" : cur == "GBp" ? "GBP" : cur == "ZAc" ? "ZAR" : (cur ?? ""); }
    public static Quote FromMeta(object meta, double[] closes)
    {
        if (meta == null) return null;
        string sym = WJ.Str(WJ.At(meta, "symbol")); if (string.IsNullOrEmpty(sym)) return null;
        string cur = WJ.Str(WJ.At(meta, "currency")) ?? ""; double dv = Div(cur);
        var q = new Quote
        {
            Sym = sym.ToUpperInvariant(), Cur = NormCur(cur), Type = WJ.Str(WJ.At(meta, "instrumentType")) ?? "",
            Name = (sym.EndsWith(".TA") ? WJ.Str(WJ.At(meta, "longName")) : null) ?? WJ.Str(WJ.At(meta, "shortName")) ?? WJ.Str(WJ.At(meta, "longName")) ?? sym,
            Exch = WJ.Str(WJ.At(meta, "fullExchangeName")) ?? WJ.Str(WJ.At(meta, "exchangeName")) ?? "",
            Price = WJ.Num(WJ.At(meta, "regularMarketPrice"), double.NaN) / dv,
            Time = (long)WJ.Num(WJ.At(meta, "regularMarketTime"), 0)
        };
        if (double.IsNaN(q.Price) && closes.Length > 0) q.Price = closes[closes.Length - 1] / dv;
        if (double.IsNaN(q.Price)) return null;
        q.Prev = WJ.Num(WJ.At(meta, "previousClose"), WJ.Num(WJ.At(meta, "chartPreviousClose"), double.NaN)) / dv;
        double pct = WJ.Num(WJ.At(meta, "regularMarketChangePercent"), double.NaN);
        q.Pct = !double.IsNaN(pct) ? pct : (q.Prev > 0 ? (q.Price - q.Prev) / q.Prev * 100 : 0);
        q.Spark = closes.Select(v => v / dv).ToArray();
        long now = Unix(DateTime.UtcNow);
        long rs = (long)WJ.Num(WJ.At(meta, "currentTradingPeriod", "regular", "start"), 0), re = (long)WJ.Num(WJ.At(meta, "currentTradingPeriod", "regular", "end"), 0);
        q.State = StateOf(q.Type, q.Time, rs, re, now, out q.DelayMin);
        return q;
    }
    public static string StateOf(string type, long t, long regStart, long regEnd, long now, out int delayMin)
    {
        delayMin = 0; long age = Math.Max(0, now - t);
        if (type == "CRYPTOCURRENCY") return age > 900 ? "stale" : "live";
        if (regEnd > regStart && (now < regStart || now > regEnd)) return "closed";
        if (age > 300) { delayMin = (int)Math.Min(999, Math.Round(age / 60.0)); return "delayed"; }
        return "live";
    }
    public static string Interval(string range)
    {
        switch (range) { case "1d": return "5m"; case "5d": return "30m"; case "1mo": return "90m"; case "6mo": case "ytd": case "1y": return "1d"; case "5y": return "1wk"; default: return "1mo"; }
    }
    public static Series ParseChart(string json, string range)
    {
        var res = WJ.At(WJ.Parse(json), "chart", "result", 0); if (res == null) return null;
        var meta = WJ.At(res, "meta");
        var ts = WJ.Arr(WJ.At(res, "timestamp")); var cl = WJ.Arr(WJ.At(res, "indicators", "quote", 0, "close"));
        var q = FromMeta(meta, new double[0]); if (q == null) return null;
        double dv = Div(WJ.Str(WJ.At(meta, "currency")));
        var T = new List<long>(); var V = new List<double>();
        for (int i = 0; i < Math.Min(ts.Length, cl.Length); i++)
        {
            if (cl[i] == null) continue; double v = WJ.Num(cl[i], double.NaN); if (double.IsNaN(v)) continue;
            T.Add((long)WJ.Num(ts[i], 0)); V.Add(v / dv);
        }
        return new Series { Sym = q.Sym, Range = range, T = T.ToArray(), V = V.ToArray(), Q = q, Got = DateTime.UtcNow };
    }
    public static List<SearchHit> ParseSearch(string json)
    {
        var r = new List<SearchHit>();
        foreach (var it in WJ.Arr(WJ.At(WJ.Parse(json), "quotes")))
        {
            string s = WJ.Str(WJ.At(it, "symbol")); if (string.IsNullOrEmpty(s)) continue;
            string t = WJ.Str(WJ.At(it, "quoteType")) ?? "";
            if (!(t == "EQUITY" || t == "ETF" || t == "CRYPTOCURRENCY" || t == "INDEX" || t == "CURRENCY" || t == "MUTUALFUND" || t == "FUTURE")) continue;
            r.Add(new SearchHit { Sym = s.ToUpperInvariant(), Name = WJ.Str(WJ.At(it, "longname")) ?? WJ.Str(WJ.At(it, "shortname")) ?? s, Type = WJ.Str(WJ.At(it, "typeDisp")) ?? t, Exch = WJ.Str(WJ.At(it, "exchDisp")) ?? "" });
        }
        return r;
    }

    // ---- big-window calls (async)
    public static void Chart(Dispatcher d, string sym, string range, Action<Series> ok, Action<string> fail)
    {
        string key = sym + "|" + range; Series c;
        lock (charts) if (charts.TryGetValue(key, out c) && (DateTime.UtcNow - c.Got).TotalSeconds < (range == "1d" || range == "5d" ? 60 : 900)) { ok(c); return; }
        if (Blocked) { if (c != null) ok(c); else fail(L.T("יותר מדי בקשות, מנסה שוב בעוד דקה")); return; }
        WNet.Async(d, () =>
        {
            string url = "https://query1.finance.yahoo.com/v8/finance/chart/" + WNet.Q(sym) + "?range=" + range + "&interval=" + Interval(range) + "&includePrePost=false";
            return ParseChart(WNet.Get(url, 12000), range);
        }, s =>
        {
            if (s == null || s.V.Length == 0) { fail(L.T("אין נתונים לטווח הזה")); return; }
            lock (charts) { charts[key] = s; if (charts.Count > 60) charts.Clear(); }
            ok(s);
        }, ex => { Fail(ex); fail(Blocked ? L.T("יותר מדי בקשות, מנסה שוב בעוד דקה") : L.T("אין חיבור לנתונים כרגע")); });
    }
    public static void Search(Dispatcher d, string text, Action<List<SearchHit>> ok)
    {
        if (string.IsNullOrWhiteSpace(text)) { ok(new List<SearchHit>()); return; }
        WNet.Async(d, () => SearchNow(text),
            ok, ex => { Fail(ex); ok(null); });
    }


    // ---- v0.12.1: wider search. Hebrew names of Israeli issuers / companies are translated, Tel Aviv (.TA) results get their full names,
    // and results are ranked by how many of the typed words they match (so "ילין S&P 500" finds Yelin Lapidot's S&P 500 fund first).
    static readonly string[,] HeAlias = {
        { "ילין לפידות", "Yelin Lapidot" }, { "ילין", "Yelin Lapidot" }, { "הראל", "Harel" }, { "קסם", "Kesem" }, { "תכלית", "Tachlit" }, { "מגדל", "Migdal" },
        { "אי.בי.אי", "IBI" }, { "איביאי", "IBI" }, { "פסגות", "Psagot" }, { "מור", "More" }, { "אנליסט", "Analyst" }, { "מיטב", "Meitav" }, { "אלטשולר", "Altshuler" },
        { "איילון", "Ayalon" }, { "סיגמא", "Sigma" }, { "טבע", "Teva" }, { "לאומי", "Leumi" }, { "הפועלים", "Hapoalim" }, { "פועלים", "Hapoalim" }, { "דיסקונט", "Discount" },
        { "מזרחי", "Mizrahi" }, { "הבינלאומי", "First International" }, { "אלביט", "Elbit" }, { "נייס", "Nice" }, { "בזק", "Bezeq" }, { "אל על", "El Al" },
        { "דלק", "Delek" }, { "שופרסל", "Shufersal" }, { "עזריאלי", "Azrieli" }, { "אמות", "Amot" }, { "כיל", "ICL" }, { "שטראוס", "Strauss" }, { "פרטנר", "Partner" },
        { "סלקום", "Cellcom" }, { "אורמת", "Ormat" }, { "נובה", "Nova" }, { "טאואר", "Tower Semiconductor" }, { "קמטק", "Camtek" }, { "הפניקס", "Phoenix" },
        { "כלל ביטוח", "Clal" }, { "מנורה", "Menora" }, { "אנרג'יאן", "Energean" }, { "ניו מד", "NewMed" }, { "אלקטרה", "Electra" }, { "שיכון ובינוי", "Shikun" },
        { "נאסד\"ק", "Nasdaq" }, { "נאסדק", "Nasdaq" }, { "אס אנד פי", "S&P 500" }, { "אס.אנד.פי", "S&P 500" }, { "ביטקוין", "Bitcoin" }, { "אתריום", "Ethereum" },
        { "אפל", "Apple" }, { "טסלה", "Tesla" }, { "מיקרוסופט", "Microsoft" }, { "גוגל", "Alphabet" }, { "אמזון", "Amazon" }, { "אנבידיה", "Nvidia" }, { "אינבידיה", "Nvidia" },
        { "מטא", "Meta Platforms" }, { "נטפליקס", "Netflix" }, { "דולר שקל", "USDILS=X" }, { "דולר", "USDILS=X" }, { "יורו", "EURILS=X" }, { "זהב", "Gold" },
        { "תל אביב 35", "TA-35" }, { "ת\"א 35", "TA-35" }, { "תא 35", "TA-35" }, { "תל אביב 125", "TA-125" }, { "ת\"א 125", "TA-125" },
        { "קרן סל", "ETF" }, { "קרנות סל", "ETF" }, { "מחקה", "" }, { "מדד", "" }, { "קרן", "" }
    };
    static readonly string[] Issuers = { "Yelin Lapidot", "Harel", "Kesem", "Tachlit", "Migdal", "IBI", "Psagot", "More", "Analyst", "Meitav", "Altshuler", "Ayalon", "Sigma" };
    public static bool HasHebrew(string s) { return s != null && s.Any(ch => ch >= '\u0590' && ch <= '\u05FF'); }
    public static string Translate(string text)
    {
        string q = " " + (text ?? "").Trim() + " ";
        var pairs = new List<KeyValuePair<string, string>>();
        for (int i = 0; i < HeAlias.GetLength(0); i++) pairs.Add(new KeyValuePair<string, string>(HeAlias[i, 0], HeAlias[i, 1]));
        foreach (var p in pairs.OrderByDescending(x => x.Key.Length)) if (q.Contains(p.Key)) q = q.Replace(p.Key, " " + p.Value + " ");
        q = new string(q.Select(ch => ch >= '\u0590' && ch <= '\u05FF' ? ' ' : ch).ToArray());
        return string.Join(" ", q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
    }
    public static List<string> Terms(string text) { return (text ?? "").ToLowerInvariant().Split(new[] { ' ', ',', '-', '(', ')' }, StringSplitOptions.RemoveEmptyEntries).Where(t => t.Length >= 2 || char.IsDigit(t[0])).Distinct().ToList(); }
    public static int Score(SearchHit h, List<string> terms) { string n = ((h.Name ?? "") + " " + (h.Sym ?? "")).ToLowerInvariant(); return terms.Count(t => n.Contains(t)); }
    public static List<SearchHit> SearchNow(string text)
    {
        string q = Translate(text); if (q.Length == 0) return new List<SearchHit>();
        var terms = Terms(q);
        string url = "https://query1.finance.yahoo.com/v1/finance/search?q={0}&quotesCount=25&newsCount=0&listsCount=0&enableFuzzyQuery=true";
        var hits = ParseSearch(WNet.Get(string.Format(url, WNet.Q(q)), 8000));
        if (terms.Count > 1 && !hits.Take(5).Any(h => Score(h, terms) >= Math.Min(2, terms.Count)))
        {   // nothing for the whole phrase: search by the first words (the issuer) and rank by the rest
            string head = q.Split(' ')[0] + (q.Split(' ').Length > 1 && !q.Split(' ')[1].Any(char.IsDigit) && q.Split(' ')[1].IndexOf('&') < 0 && q.Split(' ')[1].ToUpperInvariant() != "ETF" ? " " + q.Split(' ')[1] : "");
            try { foreach (var h in ParseSearch(WNet.Get(string.Format(url, WNet.Q(head)), 8000))) if (!hits.Any(x => x.Sym == h.Sym)) hits.Add(h); } catch { }
        }
        var qTerms = Terms(q); string issuer = Issuers.FirstOrDefault(x => qTerms.Contains(x.ToLowerInvariant().Split(' ')[0]));
        if (issuer != null)
        {   // an Israeli fund house was named: always list its funds too, and rank them first
            try { foreach (var h in ParseSearch(WNet.Get(string.Format(url, WNet.Q(issuer)), 8000))) if (!hits.Any(x => x.Sym == h.Sym)) hits.Add(h); } catch { }
            terms.Add(issuer.ToLowerInvariant()); terms.Add(issuer.ToLowerInvariant().Split(' ')[0]);
        }
        var ta = hits.Where(h => h.Sym.EndsWith(".TA")).Select(h => h.Sym).Take(20).ToList();
        if (ta.Count > 0)
        {   // Yahoo cuts Tel Aviv fund names ("YELIN LAPIDOT MUTU"): take the full name from the quote
            try
            {
                var o = WJ.Parse(WNet.Get("https://query1.finance.yahoo.com/v7/finance/spark?symbols=" + string.Join(",", ta.Select(WNet.Q)) + "&range=1d&interval=1d", 8000));
                foreach (var it in WJ.Arr(WJ.At(o, "spark", "result")))
                {
                    var m = WJ.At(it, "response", 0, "meta"); string s = WJ.Str(WJ.At(m, "symbol")), ln = WJ.Str(WJ.At(m, "longName"));
                    if (string.IsNullOrEmpty(s) || string.IsNullOrEmpty(ln)) continue;
                    foreach (var h in hits.Where(x => x.Sym == s.ToUpperInvariant())) { h.Name = ln; if (string.IsNullOrEmpty(h.Exch)) h.Exch = "Tel Aviv"; }
                }
            }
            catch { }
        }
        var ranked = Rank(hits, terms);
        int top = ranked.Count == 0 ? 0 : Score(ranked[0], terms);
        if (top >= 2) ranked = ranked.Where(h => Score(h, terms) >= 1).ToList();   // drop fuzzy junk once real matches exist
        return ranked;
    }
    public static List<SearchHit> Rank(List<SearchHit> hits, List<string> terms)
    {
        return hits.Select((h, i) => new { h, i, s = Score(h, terms) }).OrderByDescending(x => x.s).ThenBy(x => x.i).Select(x => x.h).ToList();
    }
    // ---- formatting
    public static string Price(double p, string cur)
    {
        string n = double.IsNaN(p) ? "—" : Math.Abs(p) >= 1000 ? p.ToString("#,##0.00", CultureInfo.InvariantCulture) : Math.Abs(p) >= 1 ? p.ToString("0.00", CultureInfo.InvariantCulture) : p.ToString("0.0000##", CultureInfo.InvariantCulture);
        string s = Sym(cur);
        return s.Length == 1 ? s + n : n + (string.IsNullOrEmpty(s) ? "" : " " + s);
    }
    static string Sym(string cur)
    {
        switch (cur) { case "USD": return "$"; case "ILS": return "\u20AA"; case "EUR": return "\u20AC"; case "GBP": return "\u00A3"; case "JPY": return "\u00A5"; case "CNY": return "\u00A5"; case "INR": return "\u20B9"; }
        return cur ?? "";
    }
    public static string Pct(double p) { return (p >= 0 ? "+" : "\u2212") + Math.Abs(p).ToString("0.00", CultureInfo.InvariantCulture) + "%"; }
    public static string StateText(Quote q)
    {
        if (q == null) return "";
        if (q.State == "delayed") return string.Format(L.T("באיחור של כ-{0} דק'"), q.DelayMin);
        if (q.State == "closed") return L.T("השוק סגור");
        if (q.State == "stale") return L.T("לא עודכן לאחרונה");
        return L.T("חי");
    }
    public static string Short(string sym)
    {
        if (sym == null) return "";
        if (sym.EndsWith("=X")) { string s = sym.Substring(0, sym.Length - 2); return s.Length == 6 ? s.Substring(0, 3) + "/" + s.Substring(3) : s; }
        return sym.StartsWith("^") ? sym.Substring(1) : sym;
    }
}

// a small trend line
static class Spark
{
    public static FrameworkElement Make(double[] v, double w, double h, Color c, double prev)
    {
        var cv = new Canvas { Width = w, Height = h, IsHitTestVisible = false, FlowDirection = FlowDirection.LeftToRight };
        if (v == null || v.Length < 2) return cv;
        double mn = v.Min(), mx = v.Max(); if (!double.IsNaN(prev) && prev > 0) { mn = Math.Min(mn, prev); mx = Math.Max(mx, prev); }
        double rg = mx - mn; if (rg <= 0) rg = 1;
        var pts = new PointCollection();
        for (int i = 0; i < v.Length; i++) pts.Add(new Point(i * w / (v.Length - 1), h - 2 - (v[i] - mn) / rg * (h - 4)));
        var fill = new PointCollection(pts); fill.Add(new Point(w, h)); fill.Add(new Point(0, h));
        cv.Children.Add(new Polygon { Points = fill, Fill = new LinearGradientBrush(Color.FromArgb(0x55, c.R, c.G, c.B), Color.FromArgb(0, c.R, c.G, c.B), 90) });
        if (!double.IsNaN(prev) && prev > 0) { double y = h - 2 - (prev - mn) / rg * (h - 4); cv.Children.Add(new Line { X1 = 0, X2 = w, Y1 = y, Y2 = y, Stroke = new SolidColorBrush(Color.FromArgb(0x50, c.R, c.G, c.B)), StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 2, 3 } }); }
        cv.Children.Add(new Polyline { Points = pts, Stroke = new SolidColorBrush(c), StrokeThickness = 1.6, StrokeLineJoin = PenLineJoin.Round });
        return cv;
    }
}

// ---------------------------------------------------------------- the desktop watchlist widget
class StocksWidget : DeskCard
{
    List<string> watch = new List<string>();
    public StocksWidget(WCfg c) : base("stocks", c) { Market.Updated += OnData; }
    public override void Stop() { Market.Updated -= OnData; Market.Unwant(this); }
    void OnData() { Build(); }
    public override void Refresh(WidgetsCfg all)
    {
        var nw = all.watch.ToList();
        if (!nw.SequenceEqual(watch)) { watch = nw; Market.Want(this, watch.Take(C.rows), Dispatcher); Build(); }
    }
    protected override void OnBodyClick() { StocksWindow.Open(null, false); }
    protected override void AddMenu(List<MItem> items) { items.Add(new MItem(L.T("פתח מניות וקריפטו"), "\uE9D2", () => StocksWindow.Open(null, false))); }
    protected override void Build()
    {
        Market.Want(this, watch.Take(C.rows), Dispatcher);
        bool h = C.orient == "h";
        var root = new StackPanel();
        var hd = new Grid { Margin = new Thickness(2, 0, 0, 10) };
        hd.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); hd.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var tl = new StackPanel { Orientation = Orientation.Horizontal };
        var ic = Icon("\uE9D2", 15, 0.85); ic.Margin = new Thickness(0, 0, 8, 0); ic.VerticalAlignment = VerticalAlignment.Center; tl.Children.Add(ic);
        tl.Children.Add(T(L.T("מניות וקריפטו"), 14, true, 0.92));
        if (Market.Blocked) { var w = T("  · " + L.T("מושהה לרגע"), 11.5, false, 0.55); w.VerticalAlignment = VerticalAlignment.Center; tl.Children.Add(w); }
        hd.Children.Add(tl);
        var add = IconBtn("\uE710", 12, () => StocksWindow.Open(null, true)); add.Width = add.Height = 26; add.Margin = new Thickness(0, -4, -4, -4); Grid.SetColumn(add, 1); hd.Children.Add(add);
        root.Children.Add(hd);
        var list = new StackPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical };
        var syms = watch.Take(C.rows).ToList();
        if (syms.Count == 0) list.Children.Add(T(L.T("הרשימה ריקה. לחץ + כדי להוסיף"), 12.5, false, 0.6));
        foreach (var s in syms) list.Children.Add(h ? Tile(s) : Row(s));
        root.Children.Add(list);
        Card.Child = root;
    }
    FrameworkElement Row(string sym)
    {
        var q = Market.Get(sym);
        var g = new Grid { Width = 300, Margin = new Thickness(0, 3, 0, 3), Background = Brushes.Transparent, Tag = "ia", Cursor = Cursors.Hand };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
        var a = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        a.Children.Add(T(Market.Short(sym), 14, true, 1));
        a.Children.Add(T(q == null ? "…" : q.Name, 11, false, 0.55));
        g.Children.Add(a);
        if (q != null)
        {
            var col = q.Pct >= 0 ? Up : Down;
            var sp = Spark.Make(q.Spark, 62, 26, col, q.Prev); sp.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(sp, 1); g.Children.Add(sp);
            var b = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var pr = T(Market.Price(q.Price, q.Cur), 13.5, true, 1); pr.HorizontalAlignment = HorizontalAlignment.Right; pr.FlowDirection = FlowDirection.LeftToRight; b.Children.Add(pr);
            var pill = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(6, 1, 6, 1), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 0),
                Background = new SolidColorBrush(Color.FromArgb(0x38, col.R, col.G, col.B)), ToolTip = Market.StateText(q) };
            var pt = new TextBlock { Text = Market.Pct(q.Pct) + (q.State == "delayed" ? " \u23F1" : q.State == "closed" ? " \u25CF" : ""), FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(col), FlowDirection = FlowDirection.LeftToRight };
            pill.Child = pt; b.Children.Add(pill);
            Grid.SetColumn(b, 2); g.Children.Add(b);
        }
        g.ToolTip = q == null ? sym : (q.Name + " · " + Market.StateText(q));
        g.MouseLeftButtonUp += (s, e) => { e.Handled = true; StocksWindow.Open(sym, false); };
        return g;
    }
    FrameworkElement Tile(string sym)
    {
        var q = Market.Get(sym);
        var b = new Border { Width = 128, Margin = new Thickness(0, 0, 10, 0), Padding = new Thickness(10, 8, 10, 8), CornerRadius = new CornerRadius(14), Background = Fg(0.06), Tag = "ia", Cursor = Cursors.Hand };
        var sp = new StackPanel();
        sp.Children.Add(T(Market.Short(sym), 13, true, 1));
        if (q != null)
        {
            var col = q.Pct >= 0 ? Up : Down;
            var pr = T(Market.Price(q.Price, q.Cur), 14, true, 1); pr.FlowDirection = FlowDirection.LeftToRight; pr.HorizontalAlignment = HorizontalAlignment.Left; sp.Children.Add(pr);
            var pt = new TextBlock { Text = Market.Pct(q.Pct), FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(col), FlowDirection = FlowDirection.LeftToRight, HorizontalAlignment = HorizontalAlignment.Left };
            sp.Children.Add(pt);
            var spk = Spark.Make(q.Spark, 106, 26, col, q.Prev); spk.Margin = new Thickness(0, 4, 0, 0); sp.Children.Add(spk);
        }
        else sp.Children.Add(T("…", 13, false, 0.5));
        b.Child = sp; b.ToolTip = q == null ? sym : (q.Name + " · " + Market.StateText(q));
        b.MouseLeftButtonUp += (s, e) => { e.Handled = true; StocksWindow.Open(sym, false); };
        return b;
    }
}

// ---------------------------------------------------------------- one symbol pinned to the desktop
class PinWidget : DeskCard
{
    public PinWidget(string kind, WCfg c) : base(kind, c) { Market.Updated += Build; }
    public override void Stop() { Market.Updated -= Build; Market.Unwant(this); }
    protected override void OnBodyClick() { StocksWindow.Open(C.sym, false); }
    protected override void AddMenu(List<MItem> items) { items.Add(new MItem(L.T("פתח גרף"), "\uE9D2", () => StocksWindow.Open(C.sym, false))); }
    protected override void Build()
    {
        Market.Want(this, new[] { C.sym }, Dispatcher);
        var q = Market.Get(C.sym); bool h = C.orient == "h";
        var col = q == null || q.Pct >= 0 ? Up : Down;
        var root = new StackPanel { Orientation = h ? Orientation.Horizontal : Orientation.Vertical, MinWidth = h ? 0 : 170 };
        var a = new StackPanel { Margin = h ? new Thickness(0, 0, 14, 0) : new Thickness(0) };
        var top = new StackPanel { Orientation = Orientation.Horizontal };
        top.Children.Add(T(Market.Short(C.sym), 14, true, 1));
        if (q != null && q.State != "live") { var st = T("  " + Market.StateText(q), 10.5, false, 0.5); st.VerticalAlignment = VerticalAlignment.Center; top.Children.Add(st); }
        a.Children.Add(top);
        if (q != null) a.Children.Add(T(q.Name, 11, false, 0.55));
        var pr = T(q == null ? "…" : Market.Price(q.Price, q.Cur), 24, true, 1); pr.FlowDirection = FlowDirection.LeftToRight; pr.HorizontalAlignment = HorizontalAlignment.Left; pr.Margin = new Thickness(0, 4, 0, 0); a.Children.Add(pr);
        if (q != null) { var pt = new TextBlock { Text = Market.Pct(q.Pct), FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(col), FlowDirection = FlowDirection.LeftToRight, HorizontalAlignment = HorizontalAlignment.Left }; a.Children.Add(pt); }
        root.Children.Add(a);
        if (q != null) { var spk = Spark.Make(q.Spark, h ? 120 : 170, h ? 56 : 40, col, q.Prev); spk.Margin = h ? new Thickness(0) : new Thickness(0, 8, 0, 0); spk.VerticalAlignment = VerticalAlignment.Center; root.Children.Add(spk); }
        Card.Child = root;
    }
}
