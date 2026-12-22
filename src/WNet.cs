using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Threading;

static class WNet
{
    public static string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) DeskPods-Widgets";
    public static string Get(string url, int timeoutMs)
    {
        ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
        var rq = (HttpWebRequest)WebRequest.Create(url);
        rq.Timeout = timeoutMs; rq.ReadWriteTimeout = timeoutMs; rq.UserAgent = UserAgent; rq.Accept = "application/json";
        rq.AutomaticDecompression = DecompressionMethods.GZip;   // gzip only: a "deflate" answer (zlib-wrapped) breaks .NET's DeflateStream
        try
        {
            using (var rs = (HttpWebResponse)rq.GetResponse())
            using (var sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
        }
        catch (WebException ex) { Release(ex); throw; }
    }
    // a 4xx/5xx throws and leaves the response on the exception. Close it (StatusCode stays readable) or the two connections to that host stay checked out.
    public static void Release(Exception ex)
    {
        var we = ex as WebException; if (we == null || we.Response == null) return;
        try { we.Response.Close(); } catch { }
    }
    public static int Status(Exception ex)
    {
        var we = ex as WebException; if (we == null) return 0;
        var r = we.Response as HttpWebResponse; return r == null ? -1 : (int)r.StatusCode;
    }
    // run on a pool thread, come back on the dispatcher
    public static void Async<T>(Dispatcher d, Func<T> work, Action<T> ok, Action<Exception> fail)
    {
        ThreadPool.QueueUserWorkItem(_ =>
        {
            T r = default(T); Exception err = null;
            try { r = work(); } catch (Exception ex) { err = ex; }
            try { d.BeginInvoke(new Action(() => { try { if (err == null) ok(r); else if (fail != null) fail(err); } catch (Exception ex2) { Crash.Log("widget-async", ex2); } })); } catch { }
        });
    }
    public static string Q(string s) { return Uri.EscapeDataString(s ?? ""); }
}

static class WJ
{
    static readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    public static object Parse(string s) { return js.DeserializeObject(s); }
    public static object At(object o, params object[] path)
    {
        foreach (var p in path)
        {
            if (o == null) return null;
            if (p is string) { var d = o as IDictionary<string, object>; object v; if (d == null || !d.TryGetValue((string)p, out v)) return null; o = v; }
            else { var a = o as object[]; int i = (int)p; if (a == null || i < 0 || i >= a.Length) return null; o = a[i]; }
        }
        return o;
    }
    public static double Num(object o, double def)
    {
        if (o == null) return def;
        try { return Convert.ToDouble(o, CultureInfo.InvariantCulture); } catch { return def; }
    }
    public static string Str(object o) { return o == null ? null : Convert.ToString(o, CultureInfo.InvariantCulture); }
    public static object[] Arr(object o) { return o as object[] ?? new object[0]; }
}

static class WCulture
{
    static readonly object gate = new object(); static string cachedFor; static CultureInfo cached;
    public static CultureInfo Get()
    {
        string c = L.Code ?? "en";
        lock (gate) { if (cached != null && cachedFor == c) return cached; }
        string n = c == "he" ? "he-IL" : c == "ru" ? "ru-RU" : c == "ar" ? "ar-EG" : c == "es" ? "es-ES" : c == "fr" ? "fr-FR" : c == "de" ? "de-DE" : c == "pt" ? "pt-BR" : c == "zh" ? "zh-CN" : "en-US";
        CultureInfo ci; try { ci = (CultureInfo)CultureInfo.GetCultureInfo(n).Clone(); if (!(ci.Calendar is GregorianCalendar)) ci.DateTimeFormat.Calendar = new GregorianCalendar(); } catch { ci = CultureInfo.InvariantCulture; }
        lock (gate) { cachedFor = c; cached = ci; return ci; }
    }
}
