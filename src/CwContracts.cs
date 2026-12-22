using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

public class CwEl
{
    public string Type = "", Text = "", Sub = "", Label = "", Items = "", Value = "", Max = "", Url = "", Format = "", Tz = "", To = "";
    public int Limit = 5, Height = 0;
    // v0.13.4 translations of text / sub / label: "text_i18n": { "he": "...", "es": "..." } (or "text" itself as such a map); English / the plain text is the fallback
    public Dictionary<string, Dictionary<string, string>> Tr = new Dictionary<string, Dictionary<string, string>>();
    public string Here(string field, string plain) { Dictionary<string, string> m; if (Tr != null && Tr.TryGetValue(field, out m) && m != null) { string v; try { if (m.TryGetValue(L.Code, out v) && !string.IsNullOrEmpty(v)) return v; } catch {} if (!string.IsNullOrEmpty(plain)) return plain; if (m.TryGetValue("en", out v)) return v; } return plain; }
}

public class CwSource { public string Name = "", Url = ""; public int Refresh = 900; }

public class CwPackage
{
    public const int MaxBytes = 65536, MaxElements = 40, MaxSources = 3, MaxHosts = 5, MinRefresh = 300, MaxText = 300;
    public static readonly string[] Types = { "title", "text", "caption", "big", "divider", "spacer", "bar", "list", "image", "clock", "countdown" };
    public string Id = "", Author = "", Version = "", Json = ""; public int Width = 240;
    public Dictionary<string, string> Names = new Dictionary<string, string>(), Descs = new Dictionary<string, string>();
    public List<string> Network = new List<string>(); public List<CwSource> Sources = new List<CwSource>(); public List<CwEl> Layout = new List<CwEl>();
    public Dictionary<string, object> Sample = new Dictionary<string, object>();
    public string Repo = "";   // v0.13.1 optional "owner/name" GitHub repo of the widget (store sorting by stars)
    public string AuthorGithub = "", Logo = ""; public DateTime Published = DateTime.MinValue, Updated = DateTime.MinValue; public List<CwMedia> Media = new List<CwMedia>();
    public string Name { get { return Pick(Names); } }
    public string Desc { get { return Pick(Descs); } }
    static string Pick(Dictionary<string, string> d)
    {
        string v; string lc = ""; try { lc = L.Code; } catch { }
        if (lc != null && d.TryGetValue(lc, out v)) return v;
        if (d.TryGetValue("en", out v)) return v;
        return d.Values.FirstOrDefault() ?? "";
    }
    public static readonly Regex IdRx = new Regex(@"^[a-z0-9][a-z0-9-]{1,40}(\.[a-z0-9][a-z0-9-]{0,40}){0,4}$");
    public static readonly Regex HostRx = new Regex(@"^(?=.{4,253}$)([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,24}$");

    public static CwPackage Parse(string json, out System.Collections.Generic.List<string> err)
    {
        err = new System.Collections.Generic.List<string>();
        object[] a = new object[] { json, err };
        object r = Mod.CallOut(Modules.Community, "CwPackageParser", "Parse", a, null);
        err = a[1] as System.Collections.Generic.List<string> ?? err;
        return r as CwPackage;
    }
}
