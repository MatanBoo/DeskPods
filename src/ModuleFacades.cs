using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Text.RegularExpressions;
using System.Diagnostics;
using Microsoft.Win32;

// Host-side facades. Real implementations live in DeskPods.<Module>.dll.


static class CommunityHost
{
    public static DeskCard Make(string kind, WCfg c)
    {
        object r = Mod.Call(Modules.Community, "CommunityHostImpl", "Make", kind, c);
        return r as DeskCard;
    }
    public static DeskCard MakePkg(string id, CwPackage p, WCfg c)
    {
        object r = Mod.Call(Modules.Community, "CommunityHostImpl", "MakePkg", id, p, c);
        return r as DeskCard;
    }
}

class GamesEngine
{
    internal object Inner;
    public GamesEngine() { }
    internal GamesEngine(object inner) { Inner = inner; }
    public bool Enabled { get { return Mod.GetInstance<bool>(Inner, "Enabled", false); } }
    public List<GameInfo> AllGames { get { return Mod.GetInstance<List<GameInfo>>(Inner, "AllGames", new List<GameInfo>()); } }
    public List<GameInfo> Games { get { return Mod.GetInstance<List<GameInfo>>(Inner, "Games", new List<GameInfo>()); } }
    public bool IsHidden(string key) { object r = Mod.CallInstance(Inner, "IsHidden", key); return r is bool && (bool)r; }
    public bool SetHidden(string key, bool hidden) { object r = Mod.CallInstance(Inner, "SetHidden", key, hidden); return r is bool && (bool)r; }
    public void Enable(bool force) { Mod.CallInstance(Inner, "Enable", force); }
    public void Pause(bool on) { Mod.CallInstance(Inner, "Pause", on); }
    public void RescanAsync() { Mod.CallInstance(Inner, "RescanAsync"); }
    public void HaltKeepData() { Mod.CallInstance(Inner, "HaltKeepData"); }
    public void Resort() { Mod.CallInstance(Inner, "Resort"); }
    public GameInfo Find(string key) { return Mod.CallInstance(Inner, "Find", key) as GameInfo; }
    public bool RemoveManual(string key) { object r = Mod.CallInstance(Inner, "RemoveManual", key); return r is bool && (bool)r; }
}

class GameDetailsWindow
{
    public static Window Make(GameInfo g)
    {
        try
        {
            Type t = Mod.TypeOf(Modules.Games, "GameDetailsWindow");
            if (t == null) return null;
            return Activator.CreateInstance(t, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, new object[] { g }, null) as Window;
        }
        catch { return null; }
    }
    public static void CloseAll() { Mod.Call(Modules.Games, "GameDetailsWindow", "CloseAll"); }
}


static class RealFolders
{
    public const string MarkerName = ".deskpods.json";
    public const string LegacyMarkerName = ".matanfolder.json";
    public static string Root { get { return Mod.Get<string>(Modules.Folders, "RealFolders", "Root", default(string)); } set { Mod.Set(Modules.Folders, "RealFolders", "Root", value); } }
    public static string DeskDir { get { return Mod.Get<string>(Modules.Folders, "RealFolders", "DeskDir", default(string)); } }
    public static string PublicDesk { get { return Mod.Get<string>(Modules.Folders, "RealFolders", "PublicDesk", default(string)); } }
    public static List<string> Log { get { return Mod.Get<List<string>>(Modules.Folders, "RealFolders", "Log", default(List<string>)); } }
    public static JavaScriptSerializer js { get { return Mod.Get<JavaScriptSerializer>(Modules.Folders, "RealFolders", "js", default(JavaScriptSerializer)); } set { Mod.Set(Modules.Folders, "RealFolders", "js", value); } }
    public static bool Same(string a, string b)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "Same", a, b);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string Parent(string p)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "Parent", p);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool Exists(string p)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "Exists", p);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void Note(string s)
    {
        Mod.Call(Modules.Folders, "RealFolders", "Note", s);
    }
    public static bool IsAppDir(string dir)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "IsAppDir", dir);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static object markerLock { get { return Mod.Get<object>(Modules.Folders, "RealFolders", "markerLock", default(object)); } }
    public static string FindMarker(string dir)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "FindMarker", dir);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool MigrateMarker(string dir)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "MigrateMarker", dir);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static int MigrateAll()
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "MigrateAll");
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static string MarkerId(string dir)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "MarkerId", dir);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void WriteMarker(string dir, string id)
    {
        Mod.Call(Modules.Folders, "RealFolders", "WriteMarker", dir, id);
    }
    public static bool InAppDir(string path)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "InAppDir", path);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool Ignored(string p)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "Ignored", p);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<string> Entries(string dir)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "Entries", dir);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static string UniqueDir(string name)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "UniqueDir", name);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string DisplayOf(string p)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "DisplayOf", p);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void MovePath(string from, string to)
    {
        Mod.Call(Modules.Folders, "RealFolders", "MovePath", from, to);
    }
    public static string EnsureDir(FolderCfg f)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "EnsureDir", f);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool Movable(string p)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "Movable", p);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool Place(FolderCfg f, AppCfg a, bool migrating)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "Place", f, a, migrating);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string Resolve(AppCfg a)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "Resolve", a);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool Normalize(FolderCfg f, bool migrating)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "Normalize", f, migrating);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void RenameToName(FolderCfg f, AppCfg a)
    {
        Mod.Call(Modules.Folders, "RealFolders", "RenameToName", f, a);
    }
    public static bool Refresh(FolderCfg f, out bool changed)
    {
        object[] __a = new object[] { f, false };
        object __r = Mod.CallOut(Modules.Folders, "RealFolders", "Refresh", __a, null);
        changed = __a[1] == null ? default(bool) : (bool)__a[1];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool SyncAll()
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "SyncAll");
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<string> Release(FolderCfg f, bool keepAsWindowsFolder)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "Release", f, keepAsWindowsFolder);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static FolderCfg Convert(string dir, double px, double py, bool hasPos)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "Convert", dir, px, py, hasPos);
        if (__r == null) return default(FolderCfg);
        return (FolderCfg)__r;
    }
    public static void WriteIcon(FolderCfg f)
    {
        Mod.Call(Modules.Folders, "RealFolders", "WriteIcon", f);
    }
    public static string ToDesktop(string path)
    {
        object __r = Mod.Call(Modules.Folders, "RealFolders", "ToDesktop", path);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void WriteLog()
    {
        Mod.Call(Modules.Folders, "RealFolders", "WriteLog");
    }
}

static class CamMicLang
{
    public static string[] KeysForTest { get { return Mod.Get<string[]>(Modules.Widgets, "CamMicLang", "KeysForTest", default(string[])); } }
    public static void Add(Dictionary<string, string[]> tr)
    {
        Mod.Call(Modules.Widgets, "CamMicLang", "Add", tr);
    }
}

static class HolidayLang
{
    public static string[] KeysForTest { get { return Mod.Get<string[]>(Modules.Widgets, "HolidayLang", "KeysForTest", default(string[])); } }
    public static void Add(Dictionary<string, string[]> tr)
    {
        Mod.Call(Modules.Widgets, "HolidayLang", "Add", tr);
    }
}

class CalEvent
{
    internal object Inner;
    public CalEvent() { }
    internal CalEvent(object inner) { Inner = inner; }
}

static class Holidays
{
    public static string[] Groups { get { return Mod.Get<string[]>(Modules.Widgets, "Holidays", "Groups", default(string[])); } }
    public const string DefaultGroups = "mine";
    public const int MaxMyDays = 200;
    public static string GroupName(string g)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "GroupName", g);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<string> GroupsOn(WCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "GroupsOn", c);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static string WithGroup(WCfg c, string g, bool on)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "WithGroup", c, g, on);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool Hidden(WCfg c, string id)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Hidden", c, id);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static HebrewCalendar hc { get { return Mod.Get<HebrewCalendar>(Modules.Widgets, "Holidays", "hc", default(HebrewCalendar)); } }
    public static DateTime? Heb(int hy, int month, int day)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Heb", hy, month, day);
        if (__r == null) return default(DateTime?);
        return (DateTime?)__r;
    }
    public static int Mo(int hy, int m)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Mo", hy, m);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static IEnumerable<DateTime> Jw(int gy, Func<int, DateTime?> f)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Jw", gy, f);
        if (__r == null) return default(IEnumerable<DateTime>);
        return (IEnumerable<DateTime>)__r;
    }
    public static DateTime? Atzmaut(int hy)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Atzmaut", hy);
        if (__r == null) return default(DateTime?);
        return (DateTime?)__r;
    }
    public static DateTime? Shoah(int hy)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Shoah", hy);
        if (__r == null) return default(DateTime?);
        return (DateTime?)__r;
    }
    public static Calendar uq { get { return Mod.Get<Calendar>(Modules.Widgets, "Holidays", "uq", default(Calendar)); } }
    public static IEnumerable<DateTime> Is(int gy, int m, int d)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Is", gy, m, d);
        if (__r == null) return default(IEnumerable<DateTime>);
        return (IEnumerable<DateTime>)__r;
    }
    public static DateTime Easter(int y)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Easter", y);
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static DateTime OrthodoxEaster(int y)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "OrthodoxEaster", y);
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static DateTime NthDow(int y, int m, DayOfWeek w, int n)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "NthDow", y, m, w, n);
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static IEnumerable<DateTime> Fixed(int y, int m, int d)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Fixed", y, m, d);
        if (__r == null) return default(IEnumerable<DateTime>);
        return (IEnumerable<DateTime>)__r;
    }
    public static IEnumerable<DateTime> One(DateTime d)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "One", d);
        if (__r == null) return default(IEnumerable<DateTime>);
        return (IEnumerable<DateTime>)__r;
    }
    public static HolidayDef D(string id, string g, string he, Func<int, IEnumerable<DateTime>> f)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "D", id, g, he, f);
        if (__r == null) return default(HolidayDef);
        return (HolidayDef)__r;
    }
    public static List<HolidayDef> All { get { return Mod.Get<List<HolidayDef>>(Modules.Widgets, "Holidays", "All", default(List<HolidayDef>)); } }
    public static HolidayDef Def(string id)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Def", id);
        if (__r == null) return default(HolidayDef);
        return (HolidayDef)__r;
    }
    public static List<DateTime> Dates(string id, int year)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Dates", id, year);
        if (__r == null) return default(List<DateTime>);
        return (List<DateTime>)__r;
    }
    public static bool ValidDay(int day, int month, int year, bool yearly)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "ValidDay", day, month, year, yearly);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static DateTime? MyDate(MyDay m, int y)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "MyDate", m, y);
        if (__r == null) return default(DateTime?);
        return (DateTime?)__r;
    }
    public static List<MyDay> Sorted(IEnumerable<MyDay> l)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Sorted", l);
        if (__r == null) return default(List<MyDay>);
        return (List<MyDay>)__r;
    }
    public static List<CalEvent> Between(DateTime from, DateTime to, WCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "Holidays", "Between", from, to, c);
        if (__r == null) return default(List<CalEvent>);
        return (List<CalEvent>)__r;
    }
}

static class RadioLists
{
    public static string PathOf(string url)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "PathOf", url);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string UrlKind(string url)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "UrlKind", url);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool IsHls(string body)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "IsHls", body);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool IsMaster(string body)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "IsMaster", body);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool LooksLikePlaylist(byte[] b, int n)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "LooksLikePlaylist", b, n);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string Abs(string baseUrl, string rel)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "Abs", baseUrl, rel);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<string> Urls(string body, string baseUrl)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "Urls", body, baseUrl);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static string FirstStream(string body, string baseUrl)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "FirstStream", body, baseUrl);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<RadioVar> Variants(string body, string baseUrl)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "Variants", body, baseUrl);
        if (__r == null) return default(List<RadioVar>);
        return (List<RadioVar>)__r;
    }
    public static string PickVariant(string body, string baseUrl)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "PickVariant", body, baseUrl);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<RadioSeg> Segments(string body, string baseUrl, out int target, out bool end)
    {
        object[] __a = new object[] { body, baseUrl, 0, false };
        object __r = Mod.CallOut(Modules.Widgets, "RadioLists", "Segments", __a, null);
        target = __a[2] == null ? default(int) : (int)__a[2];
        end = __a[3] == null ? default(bool) : (bool)__a[3];
        if (__r == null) return default(List<RadioSeg>);
        return (List<RadioSeg>)__r;
    }
    public static string Resolve(string url, Func<string, string> fetch, out string kind)
    {
        object[] __a = new object[] { url, fetch, null };
        object __r = Mod.CallOut(Modules.Widgets, "RadioLists", "Resolve", __a, null);
        kind = __a[2] == null ? default(string) : (string)__a[2];
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool IsVideo(string codecs)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "IsVideo", codecs);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string AttrStr(string line, string key)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "AttrStr", line, key);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static int AttrInt(string line, string key)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioLists", "AttrInt", line, key);
        if (__r == null) return default(int);
        return (int)__r;
    }
}

class RadioVar
{
    internal object Inner;
    public RadioVar() { }
    internal RadioVar(object inner) { Inner = inner; }
}

class RadioSeg
{
    internal object Inner;
    public RadioSeg() { }
    internal RadioSeg(object inner) { Inner = inner; }
}

static class RadioType
{
    public static string Ext(string ct, string url, byte[] b, int n)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioType", "Ext", ct, url, b, n);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Magic(byte[] b, int n)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioType", "Magic", b, n);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Mime(string ext)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioType", "Mime", ext);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool Fmp4(string url)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioType", "Fmp4", url);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
}

class RadioIcy
{
    internal object Inner;
    public RadioIcy() { }
    internal RadioIcy(object inner) { Inner = inner; }
    public int Strip(byte[] src, int n, byte[] dst)
    {
        if (Inner == null) return default(int);
        object __r = Mod.CallInstance(Inner, "Strip", src, n, dst);
        if (__r == null) return default(int);
        return (int)__r;
    }
}

class RadioTs
{
    internal object Inner;
    public RadioTs() { }
    internal RadioTs(object inner) { Inner = inner; }
    public byte[] Push(byte[] data, int n)
    {
        if (Inner == null) return default(byte[]);
        object __r = Mod.CallInstance(Inner, "Push", data, n);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public void Audio(byte[] data, int pos, int len, bool pusi)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Audio", data, pos, len, pusi);
    }
    public void Flush()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Flush");
    }
    public void Psi(byte[] d, int pos, int len, bool pusi, int pid)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Psi", d, pos, len, pusi, pid);
    }
    public static bool IsAudio(int st)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioTs", "IsAudio", st);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
}

static class RadioHttp
{
    public static int icyReady { get { return Mod.Get<int>(Modules.Widgets, "RadioHttp", "icyReady", default(int)); } set { Mod.Set(Modules.Widgets, "RadioHttp", "icyReady", value); } }
    public static void Tls()
    {
        Mod.Call(Modules.Widgets, "RadioHttp", "Tls");
    }
    public static void AllowIcy()
    {
        Mod.Call(Modules.Widgets, "RadioHttp", "AllowIcy");
    }
    public static HttpWebRequest Make(string url, bool text)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioHttp", "Make", url, text);
        if (__r == null) return default(HttpWebRequest);
        return (HttpWebRequest)__r;
    }
    public static string Text(string url, RadioSession owner)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioHttp", "Text", url, owner);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static byte[] Bytes(string url, int max, RadioSession owner)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioHttp", "Bytes", url, max, owner);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
}

class RadioRelay
{
    internal object Inner;
    public RadioRelay() { }
    internal RadioRelay(object inner) { Inner = inner; }
    public static int Alive { get { return Mod.Get<int>(Modules.Widgets, "RadioRelay", "Alive", default(int)); } set { Mod.Set(Modules.Widgets, "RadioRelay", "Alive", value); } }
    public const int Cap = 1024 * 1024, Preroll = 65536;
    public static RadioRelay Open(string ext, string mime)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioRelay", "Open", ext, mime);
        if (__r == null) return default(RadioRelay);
        return (RadioRelay)__r;
    }
    public void Write(byte[] b, int n)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Write", b, n);
    }
    public void End()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "End");
    }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public void AcceptLoop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "AcceptLoop");
    }
    public void ServeObj(object o)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "ServeObj", o);
    }
    public void Serve(TcpClient c)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Serve", c);
    }
    public void StreamTo(NetworkStream ns)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "StreamTo", ns);
    }
    public static void Status(NetworkStream ns, int code, string reason)
    {
        Mod.Call(Modules.Widgets, "RadioRelay", "Status", ns, code, reason);
    }
    public static string ReadHead(NetworkStream ns)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioRelay", "ReadHead", ns);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool Req(string head, out string method, out string path)
    {
        object[] __a = new object[] { head, null, null };
        object __r = Mod.CallOut(Modules.Widgets, "RadioRelay", "Req", __a, null);
        method = __a[1] == null ? default(string) : (string)__a[1];
        path = __a[2] == null ? default(string) : (string)__a[2];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
}

class RadioMfNotify
{
    internal object Inner;
    public RadioMfNotify() { }
    internal RadioMfNotify(object inner) { Inner = inner; }
    public int EventNotify(uint ev, IntPtr p1, uint p2)
    {
        if (Inner == null) return default(int);
        object __r = Mod.CallInstance(Inner, "EventNotify", ev, p1, p2);
        if (__r == null) return default(int);
        return (int)__r;
    }
}

static class RadioMf
{
    public static int Engines { get { return Mod.Get<int>(Modules.Widgets, "RadioMf", "Engines", default(int)); } set { Mod.Set(Modules.Widgets, "RadioMf", "Engines", value); } }
    public const int SlotNet = 8, SlotLoad = 12, SlotReady = 14, SlotAuto = 29, SlotPlay = 32, SlotPause = 33, SlotGetVol = 36, SlotSetVol = 37, SlotStop = 42;
    public static Guid Callback { get { return Mod.Get<Guid>(Modules.Widgets, "RadioMf", "Callback", default(Guid)); } }
    public static int platform { get { return Mod.Get<int>(Modules.Widgets, "RadioMf", "platform", default(int)); } set { Mod.Set(Modules.Widgets, "RadioMf", "platform", value); } }
    public static void Startup()
    {
        Mod.Call(Modules.Widgets, "RadioMf", "Startup");
    }
    public static void PlatformDown()
    {
        Mod.Call(Modules.Widgets, "RadioMf", "PlatformDown");
    }
    public static IntPtr Slot(IntPtr o, int slot)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioMf", "Slot", o, slot);
        if (__r == null) return default(IntPtr);
        return (IntPtr)__r;
    }
    public static int SetVol(IntPtr o, double v)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioMf", "SetVol", o, v);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static double GetVol(IntPtr o)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioMf", "GetVol", o);
        if (__r == null) return default(double);
        return (double)__r;
    }
    public static int Source(IntPtr o, string url)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioMf", "Source", o, url);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static int Load(IntPtr o)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioMf", "Load", o);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static int Play(IntPtr o)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioMf", "Play", o);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static int Pause(IntPtr o)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioMf", "Pause", o);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static int AutoPlay(IntPtr o)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioMf", "AutoPlay", o);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static int Ready(IntPtr o)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioMf", "Ready", o);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static int Net(IntPtr o)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioMf", "Net", o);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static void Pump()
    {
        Mod.Call(Modules.Widgets, "RadioMf", "Pump");
    }
    public static IntPtr Open(RadioMfNotify notify)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioMf", "Open", notify);
        if (__r == null) return default(IntPtr);
        return (IntPtr)__r;
    }
    public static void Close(IntPtr engine)
    {
        Mod.Call(Modules.Widgets, "RadioMf", "Close", engine);
    }
    public static bool Probe(out string err)
    {
        object[] __a = new object[] { null };
        object __r = Mod.CallOut(Modules.Widgets, "RadioMf", "Probe", __a, null);
        err = __a[0] == null ? default(string) : (string)__a[0];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool ProbeCore(out string err)
    {
        object[] __a = new object[] { null };
        object __r = Mod.CallOut(Modules.Widgets, "RadioMf", "ProbeCore", __a, null);
        err = __a[0] == null ? default(string) : (string)__a[0];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
}

class RadioSession
{
    internal object Inner;
    public RadioSession() { }
    internal RadioSession(object inner) { Inner = inner; }
    public static int Alive { get { return Mod.Get<int>(Modules.Widgets, "RadioSession", "Alive", default(int)); } set { Mod.Set(Modules.Widgets, "RadioSession", "Alive", value); } }
    public static Func<byte[]> TestBytes { get { return Mod.Get<Func<byte[]>>(Modules.Widgets, "RadioSession", "TestBytes", default(Func<byte[]>)); } set { Mod.Set(Modules.Widgets, "RadioSession", "TestBytes", value); } }
    public static bool TestNoAudio { get { return Mod.Get<bool>(Modules.Widgets, "RadioSession", "TestNoAudio", default(bool)); } set { Mod.Set(Modules.Widgets, "RadioSession", "TestNoAudio", value); } }
    public static List<RadioSession> live { get { return Mod.Get<List<RadioSession>>(Modules.Widgets, "RadioSession", "live", default(List<RadioSession>)); } }
    public static int Clamp(int v)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioSession", "Clamp", v);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static RadioSession Start(string url, int volume, Dispatcher d, Action<string> onState)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioSession", "Start", url, volume, d, onState);
        if (__r == null) return default(RadioSession);
        return (RadioSession)__r;
    }
    public void SetVolume(int v)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "SetVolume", v);
    }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public void StopWait()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "StopWait");
    }
    public static void StopAll()
    {
        Mod.Call(Modules.Widgets, "RadioSession", "StopAll");
    }
    public void Signal()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Signal");
    }
    public void Join(int ms)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Join", ms);
    }
    public void Run()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Run");
    }
    public string FetchText(string u)
    {
        if (Inner == null) return default(string);
        object __r = Mod.CallInstance(Inner, "FetchText", u);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public void Direct(string url, int depth)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Direct", url, depth);
    }
    public void Serve(byte[] data)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Serve", data);
    }
    public int ReadStream(string url, int depth, ref bool started)
    {
        if (Inner == null) return default(int);
        object[] __a = new object[] { url, depth, started };
        object __r = Mod.CallInstanceOut(Inner, "ReadStream", __a);
        started = __a[2] == null ? default(bool) : (bool)__a[2];
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static bool IsList(string ct, byte[] b, int n)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioSession", "IsList", ct, b, n);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public bool PumpHls(string url)
    {
        if (Inner == null) return default(bool);
        object __r = Mod.CallInstance(Inner, "PumpHls", url);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public bool PumpHlsBody(string url, string body)
    {
        if (Inner == null) return default(bool);
        object __r = Mod.CallInstance(Inner, "PumpHlsBody", url, body);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool Decode(byte[] b, RadioTs ts, out byte[] audio, out string ext)
    {
        object[] __a = new object[] { b, ts, null, null };
        object __r = Mod.CallOut(Modules.Widgets, "RadioSession", "Decode", __a, null);
        audio = __a[2] == null ? default(byte[]) : (byte[])__a[2];
        ext = __a[3] == null ? default(string) : (string)__a[3];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public void SleepMs(int ms)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "SleepMs", ms);
    }
    public void StartOut(string playUrl)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "StartOut", playUrl);
    }
    public void EnsureEngine()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "EnsureEngine");
    }
    public void EngineLoop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "EngineLoop");
    }
    public void Poll()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Poll");
    }
    public void Enqueue(Action a)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Enqueue", a);
    }
    public void StartWpf(string playUrl)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "StartWpf", playUrl);
    }
    public void OpenWpf(string playUrl)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "OpenWpf", playUrl);
    }
    public void CloseWpf()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "CloseWpf");
    }
    public void Ui(Action a)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Ui", a);
    }
    public void Post(string st)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Post", st);
    }
    public void Fail()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Fail");
    }
}

static class SteamFriends
{
    public const int RefreshMinutes = 3, RetryMinutes = 5, Show = 6;
    public static string Url(string id64)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamFriends", "Url", id64);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static Regex BlockRx { get { return Mod.Get<Regex>(Modules.Widgets, "SteamFriends", "BlockRx", default(Regex)); } }
    public static Regex NameRx { get { return Mod.Get<Regex>(Modules.Widgets, "SteamFriends", "NameRx", default(Regex)); } }
    public static Regex GameRx { get { return Mod.Get<Regex>(Modules.Widgets, "SteamFriends", "GameRx", default(Regex)); } }
    public static Regex TagRx { get { return Mod.Get<Regex>(Modules.Widgets, "SteamFriends", "TagRx", default(Regex)); } }
    public static string Clean(string s)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamFriends", "Clean", s);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<SteamFriend> Parse(string html, out string err)
    {
        object[] __a = new object[] { html, null };
        object __r = Mod.CallOut(Modules.Widgets, "SteamFriends", "Parse", __a, null);
        err = __a[1] == null ? default(string) : (string)__a[1];
        if (__r == null) return default(List<SteamFriend>);
        return (List<SteamFriend>)__r;
    }
    public static List<SteamFriend> Online(IEnumerable<SteamFriend> all)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamFriends", "Online", all);
        if (__r == null) return default(List<SteamFriend>);
        return (List<SteamFriend>)__r;
    }
    public static List<SteamFriend> Fetch(string id64, out string err)
    {
        object[] __a = new object[] { id64, null };
        object __r = Mod.CallOut(Modules.Widgets, "SteamFriends", "Fetch", __a, null);
        err = __a[1] == null ? default(string) : (string)__a[1];
        if (__r == null) return default(List<SteamFriend>);
        return (List<SteamFriend>)__r;
    }
    public static bool Due(DateTime lastTry, string lastErr, DateTime now)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamFriends", "Due", lastTry, lastErr, now);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
}

static class SteamFriendsLang
{
    public static string[] KeysForTest { get { return Mod.Get<string[]>(Modules.Widgets, "SteamFriendsLang", "KeysForTest", default(string[])); } }
    public static void Add(Dictionary<string, string[]> tr)
    {
        Mod.Call(Modules.Widgets, "SteamFriendsLang", "Add", tr);
    }
}

static class SteamFriendsTest
{
    public static string Block(string state, string id, string name, string game)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamFriendsTest", "Block", state, id, name, game);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string SampleHtml()
    {
        object __r = Mod.Call(Modules.Widgets, "SteamFriendsTest", "SampleHtml");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public const string PrivateHtml = "<html><body class=\"flat_page profile_page private_profile responsive_page \" ><div class=\"profile_private_info\">This profile is private.</div></body></html>";
    public const string EmptyHtml = "<html><body><div class=\"profile_friends search_results\" id=\"search_results\"><div id=\"search_results_empty\" class=\"search_results_none\">Sorry, there are no players to show.</div></div></body></html>";
    public const string ErrorHtml = "<html><body><div class=\"error_ctn\"><h3>The specified profile could not be found.</h3></div></body></html>";
    public static void Pump(int ms)
    {
        Mod.Call(Modules.Widgets, "SteamFriendsTest", "Pump", ms);
    }
    public static List<FrameworkElement> Tagged(DependencyObject d, Func<string, bool> ok)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamFriendsTest", "Tagged", d, ok);
        if (__r == null) return default(List<FrameworkElement>);
        return (List<FrameworkElement>)__r;
    }
    public static SteamSnap Snap()
    {
        object __r = Mod.Call(Modules.Widgets, "SteamFriendsTest", "Snap");
        if (__r == null) return default(SteamSnap);
        return (SteamSnap)__r;
    }
    public static void Run(Action<string, bool> chk, string tmp)
    {
        Mod.Call(Modules.Widgets, "SteamFriendsTest", "Run", chk, tmp);
    }
    public static int ShotCli(string[] a)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamFriendsTest", "ShotCli", a);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static int CheckCli(string[] a)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamFriendsTest", "CheckCli", a);
        if (__r == null) return default(int);
        return (int)__r;
    }
}

static class SteamLang
{
    public static string[] KeysForTest { get { return Mod.Get<string[]>(Modules.Widgets, "SteamLang", "KeysForTest", default(string[])); } }
    public static void Add(Dictionary<string, string[]> tr)
    {
        Mod.Call(Modules.Widgets, "SteamLang", "Add", tr);
    }
}

static class StoreLang
{
    public static string[] KeysForTest { get { return Mod.Get<string[]>(Modules.Widgets, "StoreLang", "KeysForTest", default(string[])); } }
    public static void Add(Dictionary<string, string[]> tr)
    {
        Mod.Call(Modules.Widgets, "StoreLang", "Add", tr);
    }
}

static class V14Lang
{
    public static string[] KeysForTest { get { return Mod.Get<string[]>(Modules.Widgets, "V14Lang", "KeysForTest", default(string[])); } }
    public static void Add(Dictionary<string, string[]> tr)
    {
        Mod.Call(Modules.Widgets, "V14Lang", "Add", tr);
    }
}

static class V14SelfTest
{
    public static string[] New { get { return Mod.Get<string[]>(Modules.Widgets, "V14SelfTest", "New", default(string[])); } }
    public static void Pump(int ms)
    {
        Mod.Call(Modules.Widgets, "V14SelfTest", "Pump", ms);
    }
    public static List<FrameworkElement> Tagged(DependencyObject d, Func<string, bool> ok)
    {
        object __r = Mod.Call(Modules.Widgets, "V14SelfTest", "Tagged", d, ok);
        if (__r == null) return default(List<FrameworkElement>);
        return (List<FrameworkElement>)__r;
    }
    public static bool Has(List<string> t, string heKey)
    {
        object __r = Mod.Call(Modules.Widgets, "V14SelfTest", "Has", t, heKey);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool Words(string he, params string[] rest)
    {
        object __r = Mod.Call(Modules.Widgets, "V14SelfTest", "Words", he, rest);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static V14Card Make(string k, WCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "V14SelfTest", "Make", k, c);
        if (__r == null) return default(V14Card);
        return (V14Card)__r;
    }
    public static void Done(V14Card w)
    {
        Mod.Call(Modules.Widgets, "V14SelfTest", "Done", w);
    }
    public static void Run(Action<string, bool> chk, string tmp)
    {
        Mod.Call(Modules.Widgets, "V14SelfTest", "Run", chk, tmp);
    }
    public static void RunAll(Action<string, bool> chk, string tmp)
    {
        Mod.Call(Modules.Widgets, "V14SelfTest", "RunAll", chk, tmp);
    }
}

static class MicMute
{
    public static Func<bool?> TestGet { get { return Mod.Get<Func<bool?>>(Modules.Widgets, "MicMute", "TestGet", default(Func<bool?>)); } set { Mod.Set(Modules.Widgets, "MicMute", "TestGet", value); } }
    public static Action<bool> TestSet { get { return Mod.Get<Action<bool>>(Modules.Widgets, "MicMute", "TestSet", default(Action<bool>)); } set { Mod.Set(Modules.Widgets, "MicMute", "TestSet", value); } }
    public static IMMDeviceEnumerator en { get { return Mod.Get<IMMDeviceEnumerator>(Modules.Widgets, "MicMute", "en", default(IMMDeviceEnumerator)); } set { Mod.Set(Modules.Widgets, "MicMute", "en", value); } }
    public static List<IAudioEndpointVolume> Eps()
    {
        object __r = Mod.Call(Modules.Widgets, "MicMute", "Eps");
        if (__r == null) return default(List<IAudioEndpointVolume>);
        return (List<IAudioEndpointVolume>)__r;
    }
    public static void Free(List<IAudioEndpointVolume> l)
    {
        Mod.Call(Modules.Widgets, "MicMute", "Free", l);
    }
    public static bool? Muted()
    {
        object __r = Mod.Call(Modules.Widgets, "MicMute", "Muted");
        if (__r == null) return default(bool?);
        return (bool?)__r;
    }
    public static bool Set(bool mute)
    {
        object __r = Mod.Call(Modules.Widgets, "MicMute", "Set", mute);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
}

class UseEntry
{
    internal object Inner;
    public UseEntry() { }
    internal UseEntry(object inner) { Inner = inner; }
}

static class PrivacyUse
{
    public const string BasePath = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore";
    public static string BaseOverride { get { return Mod.Get<string>(Modules.Widgets, "PrivacyUse", "BaseOverride", default(string)); } set { Mod.Set(Modules.Widgets, "PrivacyUse", "BaseOverride", value); } }
    public static List<UseEntry> Read(string cap)
    {
        object __r = Mod.Call(Modules.Widgets, "PrivacyUse", "Read", cap);
        if (__r == null) return default(List<UseEntry>);
        return (List<UseEntry>)__r;
    }
    public static void Add(List<UseEntry> r, RegistryKey parent, string name, bool packaged)
    {
        Mod.Call(Modules.Widgets, "PrivacyUse", "Add", r, parent, name, packaged);
    }
    public static long Q(object o)
    {
        object __r = Mod.Call(Modules.Widgets, "PrivacyUse", "Q", o);
        if (__r == null) return default(long);
        return (long)__r;
    }
    public static List<string> InUse(IEnumerable<UseEntry> l, DateTime bootUtc, Func<string, bool> running)
    {
        object __r = Mod.Call(Modules.Widgets, "PrivacyUse", "InUse", l, bootUtc, running);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static string PackagedName(string family)
    {
        object __r = Mod.Call(Modules.Widgets, "PrivacyUse", "PackagedName", family);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string ExeName(string path)
    {
        object __r = Mod.Call(Modules.Widgets, "PrivacyUse", "ExeName", path);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static DateTime BootUtc()
    {
        object __r = Mod.Call(Modules.Widgets, "PrivacyUse", "BootUtc");
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static bool Running(string path)
    {
        object __r = Mod.Call(Modules.Widgets, "PrivacyUse", "Running", path);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<string> Now(string cap)
    {
        object __r = Mod.Call(Modules.Widgets, "PrivacyUse", "Now", cap);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static void OpenSettings(string cap)
    {
        Mod.Call(Modules.Widgets, "PrivacyUse", "OpenSettings", cap);
    }
}

class CamMicWidget
{
    internal object Inner;
    public CamMicWidget() { }
    internal CamMicWidget(object inner) { Inner = inner; }
    public bool? MutedNow { get { return Mod.GetInstance<bool?>(Inner, "MutedNow", default(bool?)); } }
    public List<string> MicApps { get { return Mod.GetInstance<List<string>>(Inner, "MicApps", default(List<string>)); } }
    public List<string> CamApps { get { return Mod.GetInstance<List<string>>(Inner, "CamApps", default(List<string>)); } }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public void PollForTest()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "PollForTest");
    }
    public void Poll()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Poll");
    }
    public void ClickMic()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "ClickMic");
    }
    public FrameworkElement UseRow(string glyph, string label, List<string> apps)
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "UseRow", glyph, label, apps);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
}

static class WidgetLang
{
    public static string[] KeysForTest { get { return Mod.Get<string[]>(Modules.Widgets, "WidgetLang", "KeysForTest", default(string[])); } }
    public static void Add(Dictionary<string, string[]> tr)
    {
        Mod.Call(Modules.Widgets, "WidgetLang", "Add", tr);
    }
}

class ListenPlay
{
    internal object Inner;
    public ListenPlay() { }
    internal ListenPlay(object inner) { Inner = inner; }
}

class ListenTop
{
    internal object Inner;
    public ListenTop() { }
    internal ListenTop(object inner) { Inner = inner; }
}

static class ListenLog
{
    public const int MinSec = 30;
    public static string PathOverride { get { return Mod.Get<string>(Modules.Widgets, "ListenLog", "PathOverride", default(string)); } set { Mod.Set(Modules.Widgets, "ListenLog", "PathOverride", value); } }
    public static string FilePath { get { return Mod.Get<string>(Modules.Widgets, "ListenLog", "FilePath", default(string)); } }
    public static object gate { get { return Mod.Get<object>(Modules.Widgets, "ListenLog", "gate", default(object)); } }
    public static List<ListenPlay> cache { get { return Mod.Get<List<ListenPlay>>(Modules.Widgets, "ListenLog", "cache", default(List<ListenPlay>)); } set { Mod.Set(Modules.Widgets, "ListenLog", "cache", value); } }
    public static string cacheFor { get { return Mod.Get<string>(Modules.Widgets, "ListenLog", "cacheFor", default(string)); } set { Mod.Set(Modules.Widgets, "ListenLog", "cacheFor", value); } }
    public static string curKey { get { return Mod.Get<string>(Modules.Widgets, "ListenLog", "curKey", default(string)); } set { Mod.Set(Modules.Widgets, "ListenLog", "curKey", value); } }
    public static ListenPlay cur { get { return Mod.Get<ListenPlay>(Modules.Widgets, "ListenLog", "cur", default(ListenPlay)); } set { Mod.Set(Modules.Widgets, "ListenLog", "cur", value); } }
    public static double curSec { get { return Mod.Get<double>(Modules.Widgets, "ListenLog", "curSec", default(double)); } set { Mod.Set(Modules.Widgets, "ListenLog", "curSec", value); } }
    public static DateTime lastFeed { get { return Mod.Get<DateTime>(Modules.Widgets, "ListenLog", "lastFeed", default(DateTime)); } set { Mod.Set(Modules.Widgets, "ListenLog", "lastFeed", value); } }
    public static bool written { get { return Mod.Get<bool>(Modules.Widgets, "ListenLog", "written", default(bool)); } set { Mod.Set(Modules.Widgets, "ListenLog", "written", value); } }
    public static DateTime LastFeed { get { return Mod.Get<DateTime>(Modules.Widgets, "ListenLog", "LastFeed", default(DateTime)); } }
    static Action _Changed;
    public static event Action Changed { add { _Changed += value; Mod.AddEvent(Modules.Widgets, "ListenLog", "Changed", value); } remove { _Changed -= value; Mod.RemoveEvent(Modules.Widgets, "ListenLog", "Changed", value); } }
    public static string Clean(string s)
    {
        object __r = Mod.Call(Modules.Widgets, "ListenLog", "Clean", s);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string AppName(string aumid)
    {
        object __r = Mod.Call(Modules.Widgets, "ListenLog", "AppName", aumid);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Line(ListenPlay p)
    {
        object __r = Mod.Call(Modules.Widgets, "ListenLog", "Line", p);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static ListenPlay ParseLine(string l)
    {
        object __r = Mod.Call(Modules.Widgets, "ListenLog", "ParseLine", l);
        if (__r == null) return default(ListenPlay);
        return (ListenPlay)__r;
    }
    public static List<ListenPlay> All()
    {
        object __r = Mod.Call(Modules.Widgets, "ListenLog", "All");
        if (__r == null) return default(List<ListenPlay>);
        return (List<ListenPlay>)__r;
    }
    public static void Append(ListenPlay p)
    {
        Mod.Call(Modules.Widgets, "ListenLog", "Append", p);
    }
    public static void Clear()
    {
        Mod.Call(Modules.Widgets, "ListenLog", "Clear");
    }
    public static void Feed(MediaSnap s, DateTime now)
    {
        Mod.Call(Modules.Widgets, "ListenLog", "Feed", s, now);
    }
    public static void Finish()
    {
        Mod.Call(Modules.Widgets, "ListenLog", "Finish");
    }
    public static DateTime From(string period, DateTime now)
    {
        object __r = Mod.Call(Modules.Widgets, "ListenLog", "From", period, now);
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static List<ListenTop> TopSongs(IEnumerable<ListenPlay> plays, int n)
    {
        object __r = Mod.Call(Modules.Widgets, "ListenLog", "TopSongs", plays, n);
        if (__r == null) return default(List<ListenTop>);
        return (List<ListenTop>)__r;
    }
    public static List<ListenTop> TopArtists(IEnumerable<ListenPlay> plays, int n)
    {
        object __r = Mod.Call(Modules.Widgets, "ListenLog", "TopArtists", plays, n);
        if (__r == null) return default(List<ListenTop>);
        return (List<ListenTop>)__r;
    }
    public static string Dur(int sec)
    {
        object __r = Mod.Call(Modules.Widgets, "ListenLog", "Dur", sec);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

class ListenWidget
{
    internal object Inner;
    public ListenWidget() { }
    internal ListenWidget(object inner) { Inner = inner; }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public string ListenKey()
    {
        if (Inner == null) return default(string);
        object __r = Mod.CallInstance(Inner, "ListenKey");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public FrameworkElement Seg(string label, string val)
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "Seg", label, val);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
}

class MediaSnap
{
    internal object Inner;
    public MediaSnap() { }
    internal MediaSnap(object inner) { Inner = inner; }
}

static class MediaCtl
{
    public static object mgr { get { return Mod.Get<object>(Modules.Widgets, "MediaCtl", "mgr", default(object)); } set { Mod.Set(Modules.Widgets, "MediaCtl", "mgr", value); } }
    public static bool Broken { get { return Mod.Get<bool>(Modules.Widgets, "MediaCtl", "Broken", default(bool)); } set { Mod.Set(Modules.Widgets, "MediaCtl", "Broken", value); } }
    public static T W<T>(Windows.Foundation.IAsyncOperation<T> op, int ms)
    {
        object __r = Mod.Call(Modules.Widgets, "MediaCtl", "W", op, ms);
        if (__r == null) return default(T);
        return (T)__r;
    }
    public static Windows.Media.Control.GlobalSystemMediaTransportControlsSession Session()
    {
        object __r = Mod.Call(Modules.Widgets, "MediaCtl", "Session");
        if (__r == null) return default(Windows.Media.Control.GlobalSystemMediaTransportControlsSession);
        return (Windows.Media.Control.GlobalSystemMediaTransportControlsSession)__r;
    }
    public static MediaSnap Poll(string lastKey)
    {
        object __r = Mod.Call(Modules.Widgets, "MediaCtl", "Poll", lastKey);
        if (__r == null) return default(MediaSnap);
        return (MediaSnap)__r;
    }
    public static void PollCore(MediaSnap r, string lastKey)
    {
        Mod.Call(Modules.Widgets, "MediaCtl", "PollCore", r, lastKey);
    }
    public static void Cmd(int c)
    {
        Mod.Call(Modules.Widgets, "MediaCtl", "Cmd", c);
    }
    public static void CmdCore(int c)
    {
        Mod.Call(Modules.Widgets, "MediaCtl", "CmdCore", c);
    }
}

static class MasterVolume
{
    public static IAudioEndpointVolume ep { get { return Mod.Get<IAudioEndpointVolume>(Modules.Widgets, "MasterVolume", "ep", default(IAudioEndpointVolume)); } set { Mod.Set(Modules.Widgets, "MasterVolume", "ep", value); } }
    public static DateTime epAt { get { return Mod.Get<DateTime>(Modules.Widgets, "MasterVolume", "epAt", default(DateTime)); } set { Mod.Set(Modules.Widgets, "MasterVolume", "epAt", value); } }
    public static IAudioEndpointVolume Ep()
    {
        object __r = Mod.Call(Modules.Widgets, "MasterVolume", "Ep");
        if (__r == null) return default(IAudioEndpointVolume);
        return (IAudioEndpointVolume)__r;
    }
    public static double Get()
    {
        object __r = Mod.Call(Modules.Widgets, "MasterVolume", "Get");
        if (__r == null) return default(double);
        return (double)__r;
    }
    public static bool Muted()
    {
        object __r = Mod.Call(Modules.Widgets, "MasterVolume", "Muted");
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void Set(double v)
    {
        Mod.Call(Modules.Widgets, "MasterVolume", "Set", v);
    }
    public static void ToggleMute()
    {
        Mod.Call(Modules.Widgets, "MasterVolume", "ToggleMute");
    }
}

class MusicWidget
{
    internal object Inner;
    public MusicWidget() { }
    internal MusicWidget(object inner) { Inner = inner; }
    public static MediaSnap DemoSnap { get { return Mod.Get<MediaSnap>(Modules.Widgets, "MusicWidget", "DemoSnap", default(MediaSnap)); } set { Mod.Set(Modules.Widgets, "MusicWidget", "DemoSnap", value); } }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public void PollNow()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "PollNow");
    }
    public static BitmapSource Decode(byte[] b)
    {
        object __r = Mod.Call(Modules.Widgets, "MusicWidget", "Decode", b);
        if (__r == null) return default(BitmapSource);
        return (BitmapSource)__r;
    }
    public void Cmd(int c)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Cmd", c);
    }
    public void PollSoon()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "PollSoon");
    }
    public FrameworkElement VolSlider()
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "VolSlider");
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public void PaintVol(double f)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "PaintVol", f);
    }
    public void UpdateVol()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "UpdateVol");
    }
    public void Show()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Show");
    }
}

class ClockWidget
{
    internal object Inner;
    public ClockWidget() { }
    internal ClockWidget(object inner) { Inner = inner; }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public void Retime()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Retime");
    }
    public string TimeStr(DateTime d)
    {
        if (Inner == null) return default(string);
        object __r = Mod.CallInstance(Inner, "TimeStr", d);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public FrameworkElement Analog(double S)
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "Analog", S);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public FrameworkElement Ring(double S)
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "Ring", S);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public FrameworkElement Wrap(FrameworkElement face, TextBlock date)
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "Wrap", face, date);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
}

class WxDay
{
    internal object Inner;
    public WxDay() { }
    internal WxDay(object inner) { Inner = inner; }
}

class WxData
{
    internal object Inner;
    public WxData() { }
    internal WxData(object inner) { Inner = inner; }
}

static class Weather
{
    public static WxData Load(WCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "Weather", "Load", c);
        if (__r == null) return default(WxData);
        return (WxData)__r;
    }
    public static WxData LoadMet(double lat, double lon, bool fahrenheit)
    {
        object __r = Mod.Call(Modules.Widgets, "Weather", "LoadMet", lat, lon, fahrenheit);
        if (__r == null) return default(WxData);
        return (WxData)__r;
    }
    public static int MetCode(string sym, out bool day)
    {
        object[] __a = new object[] { sym, false };
        object __r = Mod.CallOut(Modules.Widgets, "Weather", "MetCode", __a, null);
        day = __a[1] == null ? default(bool) : (bool)__a[1];
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static WxData ParseMet(string json, double lon, bool fahrenheit, DateTime nowUtc)
    {
        object __r = Mod.Call(Modules.Widgets, "Weather", "ParseMet", json, lon, fahrenheit, nowUtc);
        if (__r == null) return default(WxData);
        return (WxData)__r;
    }
    public static WxData Parse(string json)
    {
        object __r = Mod.Call(Modules.Widgets, "Weather", "Parse", json);
        if (__r == null) return default(WxData);
        return (WxData)__r;
    }
    public static GeoHit ipCache { get { return Mod.Get<GeoHit>(Modules.Widgets, "Weather", "ipCache", default(GeoHit)); } set { Mod.Set(Modules.Widgets, "Weather", "ipCache", value); } }
    public static DateTime ipAt { get { return Mod.Get<DateTime>(Modules.Widgets, "Weather", "ipAt", default(DateTime)); } set { Mod.Set(Modules.Widgets, "Weather", "ipAt", value); } }
    public static GeoHit IpLocate()
    {
        object __r = Mod.Call(Modules.Widgets, "Weather", "IpLocate");
        if (__r == null) return default(GeoHit);
        return (GeoHit)__r;
    }
    public static List<GeoHit> Geocode(string name)
    {
        object __r = Mod.Call(Modules.Widgets, "Weather", "Geocode", name);
        if (__r == null) return default(List<GeoHit>);
        return (List<GeoHit>)__r;
    }
    public static void SplitPlace(string text, out string city, out string country)
    {
        object[] __a = new object[] { text, null, null };
        object __r = Mod.CallOut(Modules.Widgets, "Weather", "SplitPlace", __a, null);
        city = __a[1] == null ? default(string) : (string)__a[1];
        country = __a[2] == null ? default(string) : (string)__a[2];
    }
    public static List<GeoHit> FilterCountry(List<GeoHit> all, string country)
    {
        object __r = Mod.Call(Modules.Widgets, "Weather", "FilterCountry", all, country);
        if (__r == null) return default(List<GeoHit>);
        return (List<GeoHit>)__r;
    }
    public static List<GeoHit> ParseGeo(string json)
    {
        object __r = Mod.Call(Modules.Widgets, "Weather", "ParseGeo", json);
        if (__r == null) return default(List<GeoHit>);
        return (List<GeoHit>)__r;
    }
    public static string Text(int code)
    {
        object __r = Mod.Call(Modules.Widgets, "Weather", "Text", code);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static FrameworkElement Icon(int code, bool day, double S)
    {
        object __r = Mod.Call(Modules.Widgets, "Weather", "Icon", code, day, S);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
}

class WeatherWidget
{
    internal object Inner;
    public WeatherWidget() { }
    internal WeatherWidget(object inner) { Inner = inner; }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public string Key { get { return Mod.GetInstance<string>(Inner, "Key", default(string)); } }
    public static WxData DemoData { get { return Mod.Get<WxData>(Modules.Widgets, "WeatherWidget", "DemoData", default(WxData)); } set { Mod.Set(Modules.Widgets, "WeatherWidget", "DemoData", value); } }
    public void Fetch()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Fetch");
    }
}

static class PerfInfo
{
    public static bool have { get { return Mod.Get<bool>(Modules.Widgets, "PerfInfo", "have", default(bool)); } set { Mod.Set(Modules.Widgets, "PerfInfo", "have", value); } }
    public static double Cpu()
    {
        object __r = Mod.Call(Modules.Widgets, "PerfInfo", "Cpu");
        if (__r == null) return default(double);
        return (double)__r;
    }
    public static void Mem(out double usedGb, out double totalGb, out double pct)
    {
        object[] __a = new object[] { 0, 0, 0 };
        object __r = Mod.CallOut(Modules.Widgets, "PerfInfo", "Mem", __a, null);
        usedGb = __a[0] == null ? default(double) : (double)__a[0];
        totalGb = __a[1] == null ? default(double) : (double)__a[1];
        pct = __a[2] == null ? default(double) : (double)__a[2];
    }
    public static List<DriveInfo> Disks()
    {
        object __r = Mod.Call(Modules.Widgets, "PerfInfo", "Disks");
        if (__r == null) return default(List<DriveInfo>);
        return (List<DriveInfo>)__r;
    }
    public static string Gb(double v)
    {
        object __r = Mod.Call(Modules.Widgets, "PerfInfo", "Gb", v);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

class PerfWidget
{
    internal object Inner;
    public PerfWidget() { }
    internal PerfWidget(object inner) { Inner = inner; }
    public static string[] All { get { return Mod.Get<string[]>(Modules.Widgets, "PerfWidget", "All", default(string[])); } }
    public static HashSet<string> On(WCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "PerfWidget", "On", c);
        if (__r == null) return default(HashSet<string>);
        return (HashSet<string>)__r;
    }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public FrameworkElement Bar(string label, out TextBlock val, out Border fill, out TextBlock temp)
    {
        if (Inner == null) return default(FrameworkElement);
        object[] __a = new object[] { label, null, null, null };
        object __r = Mod.CallInstanceOut(Inner, "Bar", __a);
        val = __a[1] == null ? default(TextBlock) : (TextBlock)__a[1];
        fill = __a[2] == null ? default(Border) : (Border)__a[2];
        temp = __a[3] == null ? default(TextBlock) : (TextBlock)__a[3];
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public void DemoBars(Action<FrameworkElement> add, HashSet<string> on)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "DemoBars", add, on);
    }
    public static string Deg(double c)
    {
        object __r = Mod.Call(Modules.Widgets, "PerfWidget", "Deg", c);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

static class GpuInfo
{
    public static double Usage { get { return Mod.Get<double>(Modules.Widgets, "GpuInfo", "Usage", default(double)); } set { Mod.Set(Modules.Widgets, "GpuInfo", "Usage", value); } }
    public static string Name { get { return Mod.Get<string>(Modules.Widgets, "GpuInfo", "Name", default(string)); } set { Mod.Set(Modules.Widgets, "GpuInfo", "Name", value); } }
    public static System.Threading.Timer timer { get { return Mod.Get<System.Threading.Timer>(Modules.Widgets, "GpuInfo", "timer", default(System.Threading.Timer)); } set { Mod.Set(Modules.Widgets, "GpuInfo", "timer", value); } }
    public static string smi { get { return Mod.Get<string>(Modules.Widgets, "GpuInfo", "smi", default(string)); } set { Mod.Set(Modules.Widgets, "GpuInfo", "smi", value); } }
    public static List<System.Diagnostics.PerformanceCounter> eng { get { return Mod.Get<List<System.Diagnostics.PerformanceCounter>>(Modules.Widgets, "GpuInfo", "eng", default(List<System.Diagnostics.PerformanceCounter>)); } set { Mod.Set(Modules.Widgets, "GpuInfo", "eng", value); } }
    public static List<System.Diagnostics.PerformanceCounter> mem { get { return Mod.Get<List<System.Diagnostics.PerformanceCounter>>(Modules.Widgets, "GpuInfo", "mem", default(List<System.Diagnostics.PerformanceCounter>)); } set { Mod.Set(Modules.Widgets, "GpuInfo", "mem", value); } }
    public static DateTime engAt { get { return Mod.Get<DateTime>(Modules.Widgets, "GpuInfo", "engAt", default(DateTime)); } set { Mod.Set(Modules.Widgets, "GpuInfo", "engAt", value); } }
    public static void Want(bool on)
    {
        Mod.Call(Modules.Widgets, "GpuInfo", "Want", on);
    }
    public static string SmiPath()
    {
        object __r = Mod.Call(Modules.Widgets, "GpuInfo", "SmiPath");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool ParseSmi(string line, out string name, out double use, out double used, out double total, out double temp)
    {
        object[] __a = new object[] { line, null, 0, 0, 0, 0 };
        object __r = Mod.CallOut(Modules.Widgets, "GpuInfo", "ParseSmi", __a, null);
        name = __a[1] == null ? default(string) : (string)__a[1];
        use = __a[2] == null ? default(double) : (double)__a[2];
        used = __a[3] == null ? default(double) : (double)__a[3];
        total = __a[4] == null ? default(double) : (double)__a[4];
        temp = __a[5] == null ? default(double) : (double)__a[5];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void DropCounters()
    {
        Mod.Call(Modules.Widgets, "GpuInfo", "DropCounters");
    }
    public static void Poll()
    {
        Mod.Call(Modules.Widgets, "GpuInfo", "Poll");
    }
}

class NoteWidget
{
    internal object Inner;
    public NoteWidget() { }
    internal NoteWidget(object inner) { Inner = inner; }
    public const int MaxNotes = 30;
    public static string[] Colors { get { return Mod.Get<string[]>(Modules.Widgets, "NoteWidget", "Colors", default(string[])); } }
    public static string[] ColorNames { get { return Mod.Get<string[]>(Modules.Widgets, "NoteWidget", "ColorNames", default(string[])); } }
    public static Color ColorOf(string c)
    {
        object __r = Mod.Call(Modules.Widgets, "NoteWidget", "ColorOf", c);
        if (__r == null) return default(Color);
        return (Color)__r;
    }
    public void Tint()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Tint");
    }
    public void SetColor(string c)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "SetColor", c);
    }
    public FrameworkElement Swatches()
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "Swatches");
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public bool Editing { get { return Mod.GetInstance<bool>(Inner, "Editing", default(bool)); } }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public void ApplyLanguage()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "ApplyLanguage");
    }
    public FrameworkElement Head()
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "Head");
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public void RefreshEditing()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "RefreshEditing");
    }
    public void BeginEdit()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "BeginEdit");
    }
    public void OnDeact(object s, EventArgs e)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "OnDeact", s, e);
    }
    public void EndEdit(bool save)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "EndEdit", save);
    }
    public static string Clean(string v)
    {
        object __r = Mod.Call(Modules.Widgets, "NoteWidget", "Clean", v);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public void SaveText(string v)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "SaveText", v);
    }
    public static void NewNear(DeskCard from)
    {
        Mod.Call(Modules.Widgets, "NoteWidget", "NewNear", from);
    }
    public static string Add(WidgetsCfg c, WCfg like, bool placed, int x, int y)
    {
        object __r = Mod.Call(Modules.Widgets, "NoteWidget", "Add", c, like, placed, x, y);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Delete(WidgetsCfg c, string kind)
    {
        Mod.Call(Modules.Widgets, "NoteWidget", "Delete", c, kind);
    }
    public static void DeleteAsk(string kind, string text)
    {
        Mod.Call(Modules.Widgets, "NoteWidget", "DeleteAsk", kind, text);
    }
}

class TimerState
{
    internal object Inner;
    public TimerState() { }
    internal TimerState(object inner) { Inner = inner; }
    public TimeSpan Length { get { return Mod.GetInstance<TimeSpan>(Inner, "Length", default(TimeSpan)); } }
    public void Reset()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Reset");
    }
    public void Start(DateTime now)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Start", now);
    }
    public void Pause(DateTime now)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Pause", now);
    }
    public void Add(TimeSpan d, DateTime now)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Add", d, now);
    }
    public static TimeSpan Max0(TimeSpan t)
    {
        object __r = Mod.Call(Modules.Widgets, "TimerState", "Max0", t);
        if (__r == null) return default(TimeSpan);
        return (TimeSpan)__r;
    }
    public bool Tick(DateTime now)
    {
        if (Inner == null) return default(bool);
        object __r = Mod.CallInstance(Inner, "Tick", now);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string Fmt(TimeSpan t)
    {
        object __r = Mod.Call(Modules.Widgets, "TimerState", "Fmt", t);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

class TimerWidget
{
    internal object Inner;
    public TimerWidget() { }
    internal TimerWidget(object inner) { Inner = inner; }
    public TimerState State { get { return Mod.GetInstance<TimerState>(Inner, "State", default(TimerState)); } }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public void Update()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Update");
    }
}

static class CalInfo
{
    public static List<DateTime> WeekCells(DateTime day, DayOfWeek first)
    {
        object __r = Mod.Call(Modules.Widgets, "CalInfo", "WeekCells", day, first);
        if (__r == null) return default(List<DateTime>);
        return (List<DateTime>)__r;
    }
    public static List<DateTime> MonthCells(int year, int month, DayOfWeek first)
    {
        object __r = Mod.Call(Modules.Widgets, "CalInfo", "MonthCells", year, month, first);
        if (__r == null) return default(List<DateTime>);
        return (List<DateTime>)__r;
    }
    public static CultureInfo heb { get { return Mod.Get<CultureInfo>(Modules.Widgets, "CalInfo", "heb", default(CultureInfo)); } set { Mod.Set(Modules.Widgets, "CalInfo", "heb", value); } }
    public static string Hebrew(DateTime d)
    {
        object __r = Mod.Call(Modules.Widgets, "CalInfo", "Hebrew", d);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string HebrewDay(DateTime d)
    {
        object __r = Mod.Call(Modules.Widgets, "CalInfo", "HebrewDay", d);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

class CalendarWidget
{
    internal object Inner;
    public CalendarWidget() { }
    internal CalendarWidget(object inner) { Inner = inner; }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public void ShowForTest(DateTime d)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "ShowForTest", d);
    }
}

static class WidgetSelfTest
{
    public static void PumpW(int ms)
    {
        Mod.Call(Modules.Widgets, "WidgetSelfTest", "PumpW", ms);
    }
    public static int NetCheck(string outDir)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetSelfTest", "NetCheck", outDir);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static void Run(Action<string, bool> chk, string tmp)
    {
        Mod.Call(Modules.Widgets, "WidgetSelfTest", "Run", chk, tmp);
    }
    public static void RadioEngineTests(Action<string, bool> chk)
    {
        Mod.Call(Modules.Widgets, "WidgetSelfTest", "RadioEngineTests", chk);
    }
    public static void RadioRelayChecks(Action<string, bool> chk)
    {
        Mod.Call(Modules.Widgets, "WidgetSelfTest", "RadioRelayChecks", chk);
    }
    public static void RadioSessionChecks(Action<string, bool> chk)
    {
        Mod.Call(Modules.Widgets, "WidgetSelfTest", "RadioSessionChecks", chk);
    }
    public static byte[] RadioTsSample()
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetSelfTest", "RadioTsSample");
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static byte[] RadioTsPad(byte[] head)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetSelfTest", "RadioTsPad", head);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static byte[] RadioHttpRead(string url, out int code, out string ctype)
    {
        object[] __a = new object[] { url, 0, null };
        object __r = Mod.CallOut(Modules.Widgets, "WidgetSelfTest", "RadioHttpRead", __a, null);
        code = __a[1] == null ? default(int) : (int)__a[1];
        ctype = __a[2] == null ? default(string) : (string)__a[2];
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static bool RadioPortOpen(int port)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetSelfTest", "RadioPortOpen", port);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void KvT(List<byte> b, string s)
    {
        Mod.Call(Modules.Widgets, "WidgetSelfTest", "KvT", b, s);
    }
    public static void KvN(List<byte> b, string k)
    {
        Mod.Call(Modules.Widgets, "WidgetSelfTest", "KvN", b, k);
    }
    public static void KvI(List<byte> b, string k, int v)
    {
        Mod.Call(Modules.Widgets, "WidgetSelfTest", "KvI", b, k, v);
    }
    public static void KvS(List<byte> b, string k, string v)
    {
        Mod.Call(Modules.Widgets, "WidgetSelfTest", "KvS", b, k, v);
    }
    public static HashSet<string> Texts9(DependencyObject d)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetSelfTest", "Texts9", d);
        if (__r == null) return default(HashSet<string>);
        return (HashSet<string>)__r;
    }
    public static bool HasText(DependencyObject d, string part)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetSelfTest", "HasText", d, part);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void ShowOff(Window w, double x, double y)
    {
        Mod.Call(Modules.Widgets, "WidgetSelfTest", "ShowOff", w, x, y);
    }
    public static bool HasTip(DependencyObject d, string tip)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetSelfTest", "HasTip", d, tip);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool LtrText(DependencyObject d, string text)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetSelfTest", "LtrText", d, text);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool LtrTime(DependencyObject d)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetSelfTest", "LtrTime", d);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<FrameworkElement> Tagged(DependencyObject d, Func<string, bool> want)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetSelfTest", "Tagged", d, want);
        if (__r == null) return default(List<FrameworkElement>);
        return (List<FrameworkElement>)__r;
    }
}

static class OfficialShots
{
    public static void Pump(int ms)
    {
        Mod.Call(Modules.Widgets, "OfficialShots", "Pump", ms);
    }
    public static Quote Q(string sym, string name, double price, double pct, string cur)
    {
        object __r = Mod.Call(Modules.Widgets, "OfficialShots", "Q", sym, name, price, pct, cur);
        if (__r == null) return default(Quote);
        return (Quote)__r;
    }
    public static IEnumerable<string> AllTexts(DependencyObject d)
    {
        object __r = Mod.Call(Modules.Widgets, "OfficialShots", "AllTexts", d);
        if (__r == null) return default(IEnumerable<string>);
        return (IEnumerable<string>)__r;
    }
    public static int Cli(string[] a)
    {
        object __r = Mod.Call(Modules.Widgets, "OfficialShots", "Cli", a);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static int StoreCli(string[] a)
    {
        object __r = Mod.Call(Modules.Widgets, "OfficialShots", "StoreCli", a);
        if (__r == null) return default(int);
        return (int)__r;
    }
}

static class V014Shots
{
    public static void Pump(int ms)
    {
        Mod.Call(Modules.Widgets, "V014Shots", "Pump", ms);
    }
    public static string DemoReleases()
    {
        object __r = Mod.Call(Modules.Widgets, "V014Shots", "DemoReleases");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Save(FrameworkElement fe, string file, double scale)
    {
        Mod.Call(Modules.Widgets, "V014Shots", "Save", fe, file, scale);
    }
    public static FrameworkElement Find(DependencyObject d, Func<FrameworkElement, bool> ok)
    {
        object __r = Mod.Call(Modules.Widgets, "V014Shots", "Find", d, ok);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public static int Cli(string[] a)
    {
        object __r = Mod.Call(Modules.Widgets, "V014Shots", "Cli", a);
        if (__r == null) return default(int);
        return (int)__r;
    }
}

class SteamAchItem
{
    internal object Inner;
    public SteamAchItem() { }
    internal SteamAchItem(object inner) { Inner = inner; }
}

class SteamSale
{
    internal object Inner;
    public SteamSale() { }
    internal SteamSale(object inner) { Inner = inner; }
}

class SteamFriend
{
    internal object Inner;
    public SteamFriend() { }
    internal SteamFriend(object inner) { Inner = inner; }
}

class SteamSnap
{
    internal object Inner;
    public SteamSnap() { }
    internal SteamSnap(object inner) { Inner = inner; }
}

static class BinKv
{
    public static string Str(byte[] b, ref int i)
    {
        object[] __a = new object[] { b, i };
        object __r = Mod.CallOut(Modules.Widgets, "BinKv", "Str", __a, null);
        i = __a[1] == null ? default(int) : (int)__a[1];
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static long Long(Dictionary<string, object> d, string k)
    {
        object __r = Mod.Call(Modules.Widgets, "BinKv", "Long", d, k);
        if (__r == null) return default(long);
        return (long)__r;
    }
    public static string Text(Dictionary<string, object> d, string k)
    {
        object __r = Mod.Call(Modules.Widgets, "BinKv", "Text", d, k);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

static class SteamAch
{
    public static string SteamLang(string code)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamAch", "SteamLang", code);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<SteamAchItem> Recent(string statsDir, string account, Func<string, string> gameName, string lang, int max)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamAch", "Recent", statsDir, account, gameName, lang, max);
        if (__r == null) return default(List<SteamAchItem>);
        return (List<SteamAchItem>)__r;
    }
}

static class SteamWish
{
    public const string WishUrl = "https://api.steampowered.com/IWishlistService/GetWishlist/v1/?steamid=";
    public const string PriceUrl = "https://store.steampowered.com/api/appdetails?filters=price_overview&appids=";
    public const string NameUrl = "https://store.steampowered.com/api/appdetails?filters=basic&appids=";
    public static List<string> ParseWishlist(string json)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamWish", "ParseWishlist", json);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static List<SteamSale> ParsePrices(string json)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamWish", "ParsePrices", json);
        if (__r == null) return default(List<SteamSale>);
        return (List<SteamSale>)__r;
    }
    public static string ParseName(string json, string appid)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamWish", "ParseName", json, appid);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<SteamSale> Fetch(string steamId64, out string err)
    {
        object[] __a = new object[] { steamId64, null };
        object __r = Mod.CallOut(Modules.Widgets, "SteamWish", "Fetch", __a, null);
        err = __a[1] == null ? default(string) : (string)__a[1];
        if (__r == null) return default(List<SteamSale>);
        return (List<SteamSale>)__r;
    }
}

static class SteamData
{
    public static Func<SteamSnap> TestSnap { get { return Mod.Get<Func<SteamSnap>>(Modules.Widgets, "SteamData", "TestSnap", default(Func<SteamSnap>)); } set { Mod.Set(Modules.Widgets, "SteamData", "TestSnap", value); } }
    public static Func<List<SteamFriend>> FriendsSource { get { return Mod.Get<Func<List<SteamFriend>>>(Modules.Widgets, "SteamData", "FriendsSource", default(Func<List<SteamFriend>>)); } set { Mod.Set(Modules.Widgets, "SteamData", "FriendsSource", value); } }
    public static Func<List<SteamSale>> TestSales { get { return Mod.Get<Func<List<SteamSale>>>(Modules.Widgets, "SteamData", "TestSales", default(Func<List<SteamSale>>)); } set { Mod.Set(Modules.Widgets, "SteamData", "TestSales", value); } }
    public static Action<GameInfo> PlayOverride { get { return Mod.Get<Action<GameInfo>>(Modules.Widgets, "SteamData", "PlayOverride", default(Action<GameInfo>)); } set { Mod.Set(Modules.Widgets, "SteamData", "PlayOverride", value); } }
    public static Action<string> OpenOverride { get { return Mod.Get<Action<string>>(Modules.Widgets, "SteamData", "OpenOverride", default(Action<string>)); } set { Mod.Set(Modules.Widgets, "SteamData", "OpenOverride", value); } }
    public static List<GameInfo> ContinueList(IEnumerable<GameInfo> games, int n)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamData", "ContinueList", games, n);
        if (__r == null) return default(List<GameInfo>);
        return (List<GameInfo>)__r;
    }
    public static List<GameInfo> MostPlayed(IEnumerable<GameInfo> games, int n)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamData", "MostPlayed", games, n);
        if (__r == null) return default(List<GameInfo>);
        return (List<GameInfo>)__r;
    }
    public static long TotalMinutes(IEnumerable<GameInfo> games)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamData", "TotalMinutes", games);
        if (__r == null) return default(long);
        return (long)__r;
    }
    public static SteamSnap Read()
    {
        object __r = Mod.Call(Modules.Widgets, "SteamData", "Read");
        if (__r == null) return default(SteamSnap);
        return (SteamSnap)__r;
    }
    public static string SteamId64(string account)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamData", "SteamId64", account);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Play(GameInfo g)
    {
        Mod.Call(Modules.Widgets, "SteamData", "Play", g);
    }
    public static void Open(string uri)
    {
        Mod.Call(Modules.Widgets, "SteamData", "Open", uri);
    }
}

class SteamWidget
{
    internal object Inner;
    public SteamWidget() { }
    internal SteamWidget(object inner) { Inner = inner; }
    public static string[] Parts { get { return Mod.Get<string[]>(Modules.Widgets, "SteamWidget", "Parts", default(string[])); } }
    public static HashSet<string> On(WCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamWidget", "On", c);
        if (__r == null) return default(HashSet<string>);
        return (HashSet<string>)__r;
    }
    public static string PartName(string p)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamWidget", "PartName", p);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static SteamSnap snap { get { return Mod.Get<SteamSnap>(Modules.Widgets, "SteamWidget", "snap", default(SteamSnap)); } set { Mod.Set(Modules.Widgets, "SteamWidget", "snap", value); } }
    public static bool snapBusy { get { return Mod.Get<bool>(Modules.Widgets, "SteamWidget", "snapBusy", default(bool)); } set { Mod.Set(Modules.Widgets, "SteamWidget", "snapBusy", value); } }
    public static List<SteamSale> sales { get { return Mod.Get<List<SteamSale>>(Modules.Widgets, "SteamWidget", "sales", default(List<SteamSale>)); } set { Mod.Set(Modules.Widgets, "SteamWidget", "sales", value); } }
    public static string salesErr { get { return Mod.Get<string>(Modules.Widgets, "SteamWidget", "salesErr", default(string)); } set { Mod.Set(Modules.Widgets, "SteamWidget", "salesErr", value); } }
    public static DateTime salesAt { get { return Mod.Get<DateTime>(Modules.Widgets, "SteamWidget", "salesAt", default(DateTime)); } set { Mod.Set(Modules.Widgets, "SteamWidget", "salesAt", value); } }
    public static bool salesBusy { get { return Mod.Get<bool>(Modules.Widgets, "SteamWidget", "salesBusy", default(bool)); } set { Mod.Set(Modules.Widgets, "SteamWidget", "salesBusy", value); } }
    public static List<SteamFriend> friends { get { return Mod.Get<List<SteamFriend>>(Modules.Widgets, "SteamWidget", "friends", default(List<SteamFriend>)); } set { Mod.Set(Modules.Widgets, "SteamWidget", "friends", value); } }
    public static string friendsErr { get { return Mod.Get<string>(Modules.Widgets, "SteamWidget", "friendsErr", default(string)); } set { Mod.Set(Modules.Widgets, "SteamWidget", "friendsErr", value); } }
    public static bool friendsBusy { get { return Mod.Get<bool>(Modules.Widgets, "SteamWidget", "friendsBusy", default(bool)); } set { Mod.Set(Modules.Widgets, "SteamWidget", "friendsBusy", value); } }
    public static void ResetForTest()
    {
        Mod.Call(Modules.Widgets, "SteamWidget", "ResetForTest");
    }
    public static void FriendsDone(List<SteamFriend> l, string err, DateTime now)
    {
        Mod.Call(Modules.Widgets, "SteamWidget", "FriendsDone", l, err, now);
    }
    public const double W = 344;
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public bool ChipsOpen { get { return Mod.GetInstance<bool>(Inner, "ChipsOpen", default(bool)); } }
    public SteamSnap Snap { get { return Mod.GetInstance<SteamSnap>(Inner, "Snap", default(SteamSnap)); } }
    public void ToggleChips()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "ToggleChips");
    }
    public void TogglePart(string p)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "TogglePart", p);
    }
    public void LoadForTest()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "LoadForTest");
    }
    public void PlayForTest(int i)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "PlayForTest", i);
    }
    public void Refresh(bool force)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Refresh", force);
    }
    public void DemoData()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "DemoData");
    }
    public Border Chip(string text, bool on, Action click)
    {
        if (Inner == null) return default(Border);
        object __r = Mod.CallInstance(Inner, "Chip", text, on, click);
        if (__r == null) return default(Border);
        return (Border)__r;
    }
    public static ImageSource Img(GameInfo g, int w)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamWidget", "Img", g, w);
        if (__r == null) return default(ImageSource);
        return (ImageSource)__r;
    }
    public Border Art(GameInfo g, double w, double h, double radius)
    {
        if (Inner == null) return default(Border);
        object __r = Mod.CallInstance(Inner, "Art", g, w, h, radius);
        if (__r == null) return default(Border);
        return (Border)__r;
    }
    public Border PlayBtn(GameInfo g, double size)
    {
        if (Inner == null) return default(Border);
        object __r = Mod.CallInstance(Inner, "PlayBtn", g, size);
        if (__r == null) return default(Border);
        return (Border)__r;
    }
    public StackPanel Section(string part)
    {
        if (Inner == null) return default(StackPanel);
        object __r = Mod.CallInstance(Inner, "Section", part);
        if (__r == null) return default(StackPanel);
        return (StackPanel)__r;
    }
    public static TextBlock Rtl(TextBlock t)
    {
        object __r = Mod.Call(Modules.Widgets, "SteamWidget", "Rtl", t);
        if (__r == null) return default(TextBlock);
        return (TextBlock)__r;
    }
    public TextBlock Note(string s)
    {
        if (Inner == null) return default(TextBlock);
        object __r = Mod.CallInstance(Inner, "Note", s);
        if (__r == null) return default(TextBlock);
        return (TextBlock)__r;
    }
}

class Quote
{
    internal object Inner;
    public Quote() { }
    internal Quote(object inner) { Inner = inner; }
}

class SearchHit
{
    internal object Inner;
    public SearchHit() { }
    internal SearchHit(object inner) { Inner = inner; }
}

class Series
{
    internal object Inner;
    public Series() { }
    internal Series(object inner) { Inner = inner; }
}

static class Market
{
    public static DispatcherTimer timer { get { return Mod.Get<DispatcherTimer>(Modules.Widgets, "Market", "timer", default(DispatcherTimer)); } set { Mod.Set(Modules.Widgets, "Market", "timer", value); } }
    public static Dispatcher disp { get { return Mod.Get<Dispatcher>(Modules.Widgets, "Market", "disp", default(Dispatcher)); } set { Mod.Set(Modules.Widgets, "Market", "disp", value); } }
    public static bool busy { get { return Mod.Get<bool>(Modules.Widgets, "Market", "busy", default(bool)); } set { Mod.Set(Modules.Widgets, "Market", "busy", value); } }
    public static DateTime BlockedUntil { get { return Mod.Get<DateTime>(Modules.Widgets, "Market", "BlockedUntil", default(DateTime)); } set { Mod.Set(Modules.Widgets, "Market", "BlockedUntil", value); } }
    public static int backoff { get { return Mod.Get<int>(Modules.Widgets, "Market", "backoff", default(int)); } set { Mod.Set(Modules.Widgets, "Market", "backoff", value); } }
    public static DateTime LastOk { get { return Mod.Get<DateTime>(Modules.Widgets, "Market", "LastOk", default(DateTime)); } set { Mod.Set(Modules.Widgets, "Market", "LastOk", value); } }
    public static string LastError { get { return Mod.Get<string>(Modules.Widgets, "Market", "LastError", default(string)); } set { Mod.Set(Modules.Widgets, "Market", "LastError", value); } }
    static Action _Updated;
    public static event Action Updated { add { _Updated += value; Mod.AddEvent(Modules.Widgets, "Market", "Updated", value); } remove { _Updated -= value; Mod.RemoveEvent(Modules.Widgets, "Market", "Updated", value); } }
    public static int RefreshSec { get { return Mod.Get<int>(Modules.Widgets, "Market", "RefreshSec", default(int)); } set { Mod.Set(Modules.Widgets, "Market", "RefreshSec", value); } }
    public static Quote Get(string sym)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Get", sym);
        if (__r == null) return default(Quote);
        return (Quote)__r;
    }
    public static bool Blocked { get { return Mod.Get<bool>(Modules.Widgets, "Market", "Blocked", default(bool)); } }
    public static void PutDemo(Quote q)
    {
        Mod.Call(Modules.Widgets, "Market", "PutDemo", q);
    }
    public static void Want(object owner, IEnumerable<string> syms, Dispatcher d)
    {
        Mod.Call(Modules.Widgets, "Market", "Want", owner, syms, d);
    }
    public static void Unwant(object owner)
    {
        Mod.Call(Modules.Widgets, "Market", "Unwant", owner);
    }
    public static void StopAll()
    {
        Mod.Call(Modules.Widgets, "Market", "StopAll");
    }
    public static void Fetch(bool soon)
    {
        Mod.Call(Modules.Widgets, "Market", "Fetch", soon);
    }
    public static int FetchNow(List<string> syms)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "FetchNow", syms);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static void Fail(Exception ex)
    {
        Mod.Call(Modules.Widgets, "Market", "Fail", ex);
    }
    public static long Unix(DateTime utc)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Unix", utc);
        if (__r == null) return default(long);
        return (long)__r;
    }
    public static DateTime FromUnix(long s)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "FromUnix", s);
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static List<Quote> ParseSpark(string json)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "ParseSpark", json);
        if (__r == null) return default(List<Quote>);
        return (List<Quote>)__r;
    }
    public static double[] Closes(object resp)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Closes", resp);
        if (__r == null) return default(double[]);
        return (double[])__r;
    }
    public static double Div(string cur)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Div", cur);
        if (__r == null) return default(double);
        return (double)__r;
    }
    public static string NormCur(string cur)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "NormCur", cur);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static Quote FromMeta(object meta, double[] closes)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "FromMeta", meta, closes);
        if (__r == null) return default(Quote);
        return (Quote)__r;
    }
    public static string StateOf(string type, long t, long regStart, long regEnd, long now, out int delayMin)
    {
        object[] __a = new object[] { type, t, regStart, regEnd, now, 0 };
        object __r = Mod.CallOut(Modules.Widgets, "Market", "StateOf", __a, null);
        delayMin = __a[5] == null ? default(int) : (int)__a[5];
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Interval(string range)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Interval", range);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static Series ParseChart(string json, string range)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "ParseChart", json, range);
        if (__r == null) return default(Series);
        return (Series)__r;
    }
    public static List<SearchHit> ParseSearch(string json)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "ParseSearch", json);
        if (__r == null) return default(List<SearchHit>);
        return (List<SearchHit>)__r;
    }
    public static void Chart(Dispatcher d, string sym, string range, Action<Series> ok, Action<string> fail)
    {
        Mod.Call(Modules.Widgets, "Market", "Chart", d, sym, range, ok, fail);
    }
    public static void Search(Dispatcher d, string text, Action<List<SearchHit>> ok)
    {
        Mod.Call(Modules.Widgets, "Market", "Search", d, text, ok);
    }
    public static string[,] HeAlias { get { return Mod.Get<string[,]>(Modules.Widgets, "Market", "HeAlias", default(string[,])); } }
    public static string[] Issuers { get { return Mod.Get<string[]>(Modules.Widgets, "Market", "Issuers", default(string[])); } }
    public static string Translate(string text)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Translate", text);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<string> Terms(string text)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Terms", text);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static int Score(SearchHit h, List<string> terms)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Score", h, terms);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static List<SearchHit> SearchNow(string text)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "SearchNow", text);
        if (__r == null) return default(List<SearchHit>);
        return (List<SearchHit>)__r;
    }
    public static List<SearchHit> Rank(List<SearchHit> hits, List<string> terms)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Rank", hits, terms);
        if (__r == null) return default(List<SearchHit>);
        return (List<SearchHit>)__r;
    }
    public static string Price(double p, string cur)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Price", p, cur);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Sym(string cur)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Sym", cur);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Pct(double p)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Pct", p);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string StateText(Quote q)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "StateText", q);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Short(string sym)
    {
        object __r = Mod.Call(Modules.Widgets, "Market", "Short", sym);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

static class Spark
{
    public static FrameworkElement Make(double[] v, double w, double h, Color c, double prev)
    {
        object __r = Mod.Call(Modules.Widgets, "Spark", "Make", v, w, h, c, prev);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
}

class StocksWidget
{
    internal object Inner;
    public StocksWidget() { }
    internal StocksWidget(object inner) { Inner = inner; }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public void OnData()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "OnData");
    }
    public void Refresh(WidgetsCfg all)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Refresh", all);
    }
    public FrameworkElement Row(string sym)
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "Row", sym);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public FrameworkElement Tile(string sym)
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "Tile", sym);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
}

class PinWidget
{
    internal object Inner;
    public PinWidget() { }
    internal PinWidget(object inner) { Inner = inner; }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
}

class StocksWindow
{
    internal object Inner;
    public StocksWindow() { }
    internal StocksWindow(object inner) { Inner = inner; }
    public static StocksWindow open { get { return Mod.Get<StocksWindow>(Modules.Widgets, "StocksWindow", "open", default(StocksWindow)); } set { Mod.Set(Modules.Widgets, "StocksWindow", "open", value); } }
    public static StocksWindow Open(string sym, bool search)
    {
        object __r = Mod.Call(Modules.Widgets, "StocksWindow", "Open", sym, search);
        if (__r == null) return default(StocksWindow);
        return (StocksWindow)__r;
    }
    public static string[] Ranges { get { return Mod.Get<string[]>(Modules.Widgets, "StocksWindow", "Ranges", default(string[])); } }
    public static string[] RangeLbl { get { return Mod.Get<string[]>(Modules.Widgets, "StocksWindow", "RangeLbl", default(string[])); } }
    public static Color[] Pal { get { return Mod.Get<Color[]>(Modules.Widgets, "StocksWindow", "Pal", default(Color[])); } }
    public static Color Wc(byte a)
    {
        object __r = Mod.Call(Modules.Widgets, "StocksWindow", "Wc", a);
        if (__r == null) return default(Color);
        return (Color)__r;
    }
    public static TextBlock Lb(string t, double s, bool b, double a)
    {
        object __r = Mod.Call(Modules.Widgets, "StocksWindow", "Lb", t, s, b, a);
        if (__r == null) return default(TextBlock);
        return (TextBlock)__r;
    }
    public void ApplyStocksLanguage()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "ApplyStocksLanguage");
    }
    public Button Btn(string t, bool accent, Action a)
    {
        if (Inner == null) return default(Button);
        object __r = Mod.CallInstance(Inner, "Btn", t, accent, a);
        if (__r == null) return default(Button);
        return (Button)__r;
    }
    public void PaintRanges()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "PaintRanges");
    }
    public void OnLive()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "OnLive");
    }
    public void DoSearch()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "DoSearch");
    }
    public static FrameworkElement Pad(FrameworkElement e)
    {
        object __r = Mod.Call(Modules.Widgets, "StocksWindow", "Pad", e);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public FrameworkElement HitRow(SearchHit h)
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "HitRow", h);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public void BuildWatch()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "BuildWatch");
    }
    public FrameworkElement WatchRow(string sym)
    {
        if (Inner == null) return default(FrameworkElement);
        object __r = Mod.CallInstance(Inner, "WatchRow", sym);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public void ToggleWatch(string sym)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "ToggleWatch", sym);
    }
    public void ToggleCompare(string sym)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "ToggleCompare", sym);
    }
    public void TogglePin()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "TogglePin");
    }
    public void UpdateButtons()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "UpdateButtons");
    }
    public List<string> ChartSyms()
    {
        if (Inner == null) return default(List<string>);
        object __r = Mod.CallInstance(Inner, "ChartSyms");
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public void Select(string sym)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Select", sym);
    }
    public void UpdateHead()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "UpdateHead");
    }
    public void LoadChart()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "LoadChart");
    }
    public void Draw()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Draw");
    }
    public double X(long t)
    {
        if (Inner == null) return default(double);
        object __r = Mod.CallInstance(Inner, "X", t);
        if (__r == null) return default(double);
        return (double)__r;
    }
    public double Y(double v)
    {
        if (Inner == null) return default(double);
        object __r = Mod.CallInstance(Inner, "Y", v);
        if (__r == null) return default(double);
        return (double)__r;
    }
    public string TimeLabel(long t)
    {
        if (Inner == null) return default(string);
        object __r = Mod.CallInstance(Inner, "TimeLabel", t);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public void Hover(Point? p)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Hover", p);
    }
    public static int Nearest(long[] T, long t)
    {
        object __r = Mod.Call(Modules.Widgets, "StocksWindow", "Nearest", T, t);
        if (__r == null) return default(int);
        return (int)__r;
    }
}

static class StoreQuery
{
    public const string OfficialRepo = "MatanBoo/DeskPods";
    public static string[] Filters { get { return Mod.Get<string[]>(Modules.Widgets, "StoreQuery", "Filters", default(string[])); } }
    public static string[] Chips { get { return Mod.Get<string[]>(Modules.Widgets, "StoreQuery", "Chips", default(string[])); } }
    public static string[] Sorts { get { return Mod.Get<string[]>(Modules.Widgets, "StoreQuery", "Sorts", default(string[])); } }
    public static List<StoreItem> Official(WidgetsCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "StoreQuery", "Official", c);
        if (__r == null) return default(List<StoreItem>);
        return (List<StoreItem>)__r;
    }
    public static bool Trusted(string catalogUrl)
    {
        object __r = Mod.Call(Modules.Widgets, "StoreQuery", "Trusted", catalogUrl);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<StoreItem> Community(IEnumerable<CwEntry> list, string catalogUrl, WidgetsCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "StoreQuery", "Community", list, catalogUrl, c);
        if (__r == null) return default(List<StoreItem>);
        return (List<StoreItem>)__r;
    }
    public static List<StoreItem> Filter(IEnumerable<StoreItem> items, string filter, ICollection<string> chips)
    {
        object __r = Mod.Call(Modules.Widgets, "StoreQuery", "Filter", items, filter, chips);
        if (__r == null) return default(List<StoreItem>);
        return (List<StoreItem>)__r;
    }
    public static List<StoreItem> Sort(IEnumerable<StoreItem> items, string sort, Func<string, int> stars, int seed)
    {
        object __r = Mod.Call(Modules.Widgets, "StoreQuery", "Sort", items, sort, stars, seed);
        if (__r == null) return default(List<StoreItem>);
        return (List<StoreItem>)__r;
    }
    public static string ActionText(bool official, bool added)
    {
        object __r = Mod.Call(Modules.Widgets, "StoreQuery", "ActionText", official, added);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<string> Mine(WidgetsCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "StoreQuery", "Mine", c);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
}

static class StarCache
{
    public const int TtlHours = 6;
    public static string PathOverride { get { return Mod.Get<string>(Modules.Widgets, "StarCache", "PathOverride", default(string)); } set { Mod.Set(Modules.Widgets, "StarCache", "PathOverride", value); } }
    public static string F { get { return Mod.Get<string>(Modules.Widgets, "StarCache", "F", default(string)); } }
    public static object gate { get { return Mod.Get<object>(Modules.Widgets, "StarCache", "gate", default(object)); } }
    public static Regex RepoRx { get { return Mod.Get<Regex>(Modules.Widgets, "StarCache", "RepoRx", default(Regex)); } }
    public static bool RepoOk(string r)
    {
        object __r = Mod.Call(Modules.Widgets, "StarCache", "RepoOk", r);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static Data data { get { return Mod.Get<Data>(Modules.Widgets, "StarCache", "data", default(Data)); } set { Mod.Set(Modules.Widgets, "StarCache", "data", value); } }
    public static Data D()
    {
        object __r = Mod.Call(Modules.Widgets, "StarCache", "D");
        if (__r == null) return default(Data);
        return (Data)__r;
    }
    public static void Save()
    {
        Mod.Call(Modules.Widgets, "StarCache", "Save");
    }
    public static void ResetForTest()
    {
        Mod.Call(Modules.Widgets, "StarCache", "ResetForTest");
    }
    public static int Get(string repo)
    {
        object __r = Mod.Call(Modules.Widgets, "StarCache", "Get", repo);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static bool Fresh(string repo, DateTime now)
    {
        object __r = Mod.Call(Modules.Widgets, "StarCache", "Fresh", repo, now);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool Blocked(DateTime now)
    {
        object __r = Mod.Call(Modules.Widgets, "StarCache", "Blocked", now);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void Put(string repo, int stars, DateTime now)
    {
        Mod.Call(Modules.Widgets, "StarCache", "Put", repo, stars, now);
    }
    public static bool RateLimited(int status, string remaining, string reset, DateTime nowUtc, out DateTime until)
    {
        object[] __a = new object[] { status, remaining, reset, nowUtc, null };
        object __r = Mod.CallOut(Modules.Widgets, "StarCache", "RateLimited", __a, null);
        until = __a[4] == null ? default(DateTime) : (DateTime)__a[4];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<string> Stale(IEnumerable<string> repos, DateTime now)
    {
        object __r = Mod.Call(Modules.Widgets, "StarCache", "Stale", repos, now);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static bool Refresh(IEnumerable<string> repos)
    {
        object __r = Mod.Call(Modules.Widgets, "StarCache", "Refresh", repos);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
}

static class WorldCities
{
    public static string[] Default { get { return Mod.Get<string[]>(Modules.Widgets, "WorldCities", "Default", default(string[])); } }
    public const int Max = 8;
    public static City[] All { get { return Mod.Get<City[]>(Modules.Widgets, "WorldCities", "All", default(City[])); } }
    public static City Get(string id)
    {
        object __r = Mod.Call(Modules.Widgets, "WorldCities", "Get", id);
        if (__r == null) return default(City);
        return (City)__r;
    }
    public static string Name(City c)
    {
        object __r = Mod.Call(Modules.Widgets, "WorldCities", "Name", c);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Name(string id)
    {
        object __r = Mod.Call(Modules.Widgets, "WorldCities", "Name", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<string> Fix(List<string> ids)
    {
        object __r = Mod.Call(Modules.Widgets, "WorldCities", "Fix", ids);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static List<City> Search(string q)
    {
        object __r = Mod.Call(Modules.Widgets, "WorldCities", "Search", q);
        if (__r == null) return default(List<City>);
        return (List<City>)__r;
    }
    public static DateTime TimeIn(string id, DateTime utc)
    {
        object __r = Mod.Call(Modules.Widgets, "WorldCities", "TimeIn", id, utc);
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static List<string> Move(List<string> ids, string id, int dir)
    {
        object __r = Mod.Call(Modules.Widgets, "WorldCities", "Move", ids, id, dir);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
}

class WorldClockWidget
{
    internal object Inner;
    public WorldClockWidget() { }
    internal WorldClockWidget(object inner) { Inner = inner; }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public string ClockKey()
    {
        if (Inner == null) return default(string);
        object __r = Mod.CallInstance(Inner, "ClockKey");
        if (__r == null) return default(string);
        return (string)__r;
    }
}

static class WidgetStore
{
    public static string[] Recommended { get { return Mod.Get<string[]>(Modules.Widgets, "WidgetStore", "Recommended", default(string[])); } }
    public static string[] DefaultAdded { get { return Mod.Get<string[]>(Modules.Widgets, "WidgetStore", "DefaultAdded", default(string[])); } }
    public static string[] DefaultOn { get { return Mod.Get<string[]>(Modules.Widgets, "WidgetStore", "DefaultOn", default(string[])); } }
    public static void ApplyFreshDefaults(WidgetsCfg c)
    {
        Mod.Call(Modules.Widgets, "WidgetStore", "ApplyFreshDefaults", c);
    }
    public static void EnsureFreshDefaults()
    {
        Mod.Call(Modules.Widgets, "WidgetStore", "EnsureFreshDefaults");
    }
    public static void DeleteBuiltin(string kind)
    {
        Mod.Call(Modules.Widgets, "WidgetStore", "DeleteBuiltin", kind);
    }
    public static string[] Kinds { get { return Mod.Get<string[]>(Modules.Widgets, "WidgetStore", "Kinds", default(string[])); } }
    public static string[] CreatorOnly { get { return Mod.Get<string[]>(Modules.Widgets, "WidgetStore", "CreatorOnly", default(string[])); } }
    public static string[] NoDeveloperBadge { get { return Mod.Get<string[]>(Modules.Widgets, "WidgetStore", "NoDeveloperBadge", default(string[])); } }
    public static bool HidesDeveloperBadge(string k)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetStore", "HidesDeveloperBadge", k);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void ListingBadges(string k, out bool rec, out bool dev, out bool ver)
    {
        object[] __a = new object[] { k, false, false, false };
        object __r = Mod.CallOut(Modules.Widgets, "WidgetStore", "ListingBadges", __a, null);
        rec = __a[1] == null ? default(bool) : (bool)__a[1];
        dev = __a[2] == null ? default(bool) : (bool)__a[2];
        ver = __a[3] == null ? default(bool) : (bool)__a[3];
    }
    public static string FilePath { get { return Mod.Get<string>(Modules.Widgets, "WidgetStore", "FilePath", default(string)); } }
    public static JavaScriptSerializer js { get { return Mod.Get<JavaScriptSerializer>(Modules.Widgets, "WidgetStore", "js", default(JavaScriptSerializer)); } }
    public static object gate { get { return Mod.Get<object>(Modules.Widgets, "WidgetStore", "gate", default(object)); } }
    public static string PathOverride { get { return Mod.Get<string>(Modules.Widgets, "WidgetStore", "PathOverride", default(string)); } set { Mod.Set(Modules.Widgets, "WidgetStore", "PathOverride", value); } }
    public static string F { get { return Mod.Get<string>(Modules.Widgets, "WidgetStore", "F", default(string)); } }
    public static WidgetsCfg Parse(string json)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetStore", "Parse", json);
        if (__r == null) return default(WidgetsCfg);
        return (WidgetsCfg)__r;
    }
    public static WidgetsCfg Fix(WidgetsCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetStore", "Fix", c);
        if (__r == null) return default(WidgetsCfg);
        return (WidgetsCfg)__r;
    }
    public static void FixOne(WCfg w)
    {
        Mod.Call(Modules.Widgets, "WidgetStore", "FixOne", w);
    }
    public static string[] Styles { get { return Mod.Get<string[]>(Modules.Widgets, "WidgetStore", "Styles", default(string[])); } }
    public static string[] Designs { get { return Mod.Get<string[]>(Modules.Widgets, "WidgetStore", "Designs", default(string[])); } }
    public static WidgetsCfg Load()
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetStore", "Load");
        if (__r == null) return default(WidgetsCfg);
        return (WidgetsCfg)__r;
    }
    public static string ReadRaw()
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetStore", "ReadRaw");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Serialize(WidgetsCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetStore", "Serialize", c);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Save(WidgetsCfg c)
    {
        Mod.Call(Modules.Widgets, "WidgetStore", "Save", c);
    }
    public static WidgetsCfg Update(Action<WidgetsCfg> change)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetStore", "Update", change);
        if (__r == null) return default(WidgetsCfg);
        return (WidgetsCfg)__r;
    }
    public static string NameOf(string kind)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetStore", "NameOf", kind);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string GlyphOf(string kind)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetStore", "GlyphOf", kind);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

static class WidgetHost
{
    public static string lastRaw { get { return Mod.Get<string>(Modules.Widgets, "WidgetHost", "lastRaw", default(string)); } set { Mod.Set(Modules.Widgets, "WidgetHost", "lastRaw", value); } }
    public static Dispatcher disp { get { return Mod.Get<Dispatcher>(Modules.Widgets, "WidgetHost", "disp", default(Dispatcher)); } set { Mod.Set(Modules.Widgets, "WidgetHost", "disp", value); } }
    public static bool running { get { return Mod.Get<bool>(Modules.Widgets, "WidgetHost", "running", default(bool)); } set { Mod.Set(Modules.Widgets, "WidgetHost", "running", value); } }
    public static IEnumerable<Window> Windows { get { return Mod.Get<IEnumerable<Window>>(Modules.Widgets, "WidgetHost", "Windows", default(IEnumerable<Window>)); } }
    public static int Count { get { return Mod.Get<int>(Modules.Widgets, "WidgetHost", "Count", default(int)); } }
    public static DeskCard Find(string kind)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetHost", "Find", kind);
        if (__r == null) return default(DeskCard);
        return (DeskCard)__r;
    }
    public static void Start(Dispatcher d)
    {
        Mod.Call(Modules.Widgets, "WidgetHost", "Start", d);
    }
    public static bool checking { get { return Mod.Get<bool>(Modules.Widgets, "WidgetHost", "checking", default(bool)); } set { Mod.Set(Modules.Widgets, "WidgetHost", "checking", value); } }
    public static void CheckCommunityUpdates()
    {
        Mod.Call(Modules.Widgets, "WidgetHost", "CheckCommunityUpdates");
    }
    public static void Stop()
    {
        Mod.Call(Modules.Widgets, "WidgetHost", "Stop");
    }
    public static void Reload(bool force)
    {
        Mod.Call(Modules.Widgets, "WidgetHost", "Reload", force);
    }
    public static void Apply(WidgetsCfg c)
    {
        Mod.Call(Modules.Widgets, "WidgetHost", "Apply", c);
    }
    public static DeskCard MakeForTest(string kind, WCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetHost", "MakeForTest", kind, c);
        if (__r == null) return default(DeskCard);
        return (DeskCard)__r;
    }
    public static DeskCard Make(string kind, WCfg c)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetHost", "Make", kind, c);
        if (__r == null) return default(DeskCard);
        return (DeskCard)__r;
    }
    public static void PlaceZ()
    {
        Mod.Call(Modules.Widgets, "WidgetHost", "PlaceZ");
    }
    public static bool IsOurs(IntPtr h)
    {
        object __r = Mod.Call(Modules.Widgets, "WidgetHost", "IsOurs", h);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void SaveQuiet(Action<WidgetsCfg> change)
    {
        Mod.Call(Modules.Widgets, "WidgetHost", "SaveQuiet", change);
    }
    public static void Save(Action<WidgetsCfg> change)
    {
        Mod.Call(Modules.Widgets, "WidgetHost", "Save", change);
    }
    public static void TurnOff(string kind)
    {
        Mod.Call(Modules.Widgets, "WidgetHost", "TurnOff", kind);
    }
    public static void OpenSettings(string kind)
    {
        Mod.Call(Modules.Widgets, "WidgetHost", "OpenSettings", kind);
    }
}

class V14Card
{
    internal object Inner;
    public V14Card() { }
    internal V14Card(object inner) { Inner = inner; }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
    public List<string> TextsForTest()
    {
        if (Inner == null) return default(List<string>);
        object __r = Mod.CallInstance(Inner, "TextsForTest");
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public void BuildForTest()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "BuildForTest");
    }
}

class PingWidget
{
    internal object Inner;
    public PingWidget() { }
    internal PingWidget(object inner) { Inner = inner; }
    public static string DefaultHost { get { return Mod.Get<string>(Modules.Widgets, "PingWidget", "DefaultHost", default(string)); } set { Mod.Set(Modules.Widgets, "PingWidget", "DefaultHost", value); } }
    public string Host { get { return Mod.GetInstance<string>(Inner, "Host", default(string)); } }
    public void PollNow()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "PollNow");
    }
    public void Poll()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Poll");
    }
    public void Take(Tuple<long, NetInfo> r)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Take", r);
    }
}

class DownloadsWidget
{
    internal object Inner;
    public DownloadsWidget() { }
    internal DownloadsWidget(object inner) { Inner = inner; }
    public string Dir { get { return Mod.GetInstance<string>(Inner, "Dir", default(string)); } }
    public void LoadNow()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "LoadNow");
    }
    public int Rows { get { return Mod.GetInstance<int>(Inner, "Rows", default(int)); } }
    public void Poll()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Poll");
    }
}

class BatteryWidget
{
    internal object Inner;
    public BatteryWidget() { }
    internal BatteryWidget(object inner) { Inner = inner; }
    public void LoadNow()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "LoadNow");
    }
    public static bool SameBatt(List<BattItem> a, List<BattItem> b)
    {
        object __r = Mod.Call(Modules.Widgets, "BatteryWidget", "SameBatt", a, b);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public void Poll()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Poll");
    }
}

class CaptureWidget
{
    internal object Inner;
    public CaptureWidget() { }
    internal CaptureWidget(object inner) { Inner = inner; }
    public void Poll()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Poll");
    }
    public void Shot()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Shot");
    }
    public void ShotNowForTest()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "ShotNowForTest");
    }
}

class AlertsWidget
{
    internal object Inner;
    public AlertsWidget() { }
    internal AlertsWidget(object inner) { Inner = inner; }
    public void PollNow()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "PollNow");
    }
    public void Poll()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Poll");
    }
    public void Take(AlertSource src, List<OrefAlert> all, string err, string setting)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Take", src, all, err, setting);
    }
    public bool Mine(OrefAlert a)
    {
        if (Inner == null) return default(bool);
        object __r = Mod.CallInstance(Inner, "Mine", a);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
}

class WaterWidget
{
    internal object Inner;
    public WaterWidget() { }
    internal WaterWidget(object inner) { Inner = inner; }
    public int Today { get { return Mod.GetInstance<int>(Inner, "Today", default(int)); } }
    public void Add(int d)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Add", d);
    }
}

class DailyWidget
{
    internal object Inner;
    public DailyWidget() { }
    internal DailyWidget(object inner) { Inner = inner; }
}

class HabitsWidget
{
    internal object Inner;
    public HabitsWidget() { }
    internal HabitsWidget(object inner) { Inner = inner; }
    public void Toggle(string habit)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Toggle", habit);
    }
}

class RadioWidget
{
    internal object Inner;
    public RadioWidget() { }
    internal RadioWidget(object inner) { Inner = inner; }
    public static Action<string> TestPlay { get { return Mod.Get<Action<string>>(Modules.Widgets, "RadioWidget", "TestPlay", default(Action<string>)); } set { Mod.Set(Modules.Widgets, "RadioWidget", "TestPlay", value); } }
    public bool HasStation { get { return Mod.GetInstance<bool>(Inner, "HasStation", default(bool)); } }
    public void PlayStop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "PlayStop");
    }
    public void Begin()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Begin");
    }
    public void StopPlay()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "StopPlay");
    }
    public void Vol(int d)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Vol", d);
    }
}

class NewsWidget
{
    internal object Inner;
    public NewsWidget() { }
    internal NewsWidget(object inner) { Inner = inner; }
    public string Feed { get { return Mod.GetInstance<string>(Inner, "Feed", default(string)); } }
    public int Rows { get { return Mod.GetInstance<int>(Inner, "Rows", default(int)); } }
    public void LoadNow()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "LoadNow");
    }
    public void Load()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Load");
    }
    public void ApplyLanguage()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "ApplyLanguage");
    }
    public void Refresh(WidgetsCfg all)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Refresh", all);
    }
    public static bool IsRtl(string s)
    {
        object __r = Mod.Call(Modules.Widgets, "NewsWidget", "IsRtl", s);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
}

class CookingWidget
{
    internal object Inner;
    public CookingWidget() { }
    internal CookingWidget(object inner) { Inner = inner; }
    public static Action TestBeep { get { return Mod.Get<Action>(Modules.Widgets, "CookingWidget", "TestBeep", default(Action)); } set { Mod.Set(Modules.Widgets, "CookingWidget", "TestBeep", value); } }
    public void Start(CookPreset p)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Start", p);
    }
    public void Tick()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Tick");
    }
    public void TickAt(DateTime now)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "TickAt", now);
    }
    public static void Beep()
    {
        Mod.Call(Modules.Widgets, "CookingWidget", "Beep");
    }
    public void Remove(CookRun r)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Remove", r);
    }
    public static string RunName(CookRun r)
    {
        object __r = Mod.Call(Modules.Widgets, "CookingWidget", "RunName", r);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public void AddMinute(CookRun r)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "AddMinute", r);
    }
}

class DiscordWidget
{
    internal object Inner;
    public DiscordWidget() { }
    internal DiscordWidget(object inner) { Inner = inner; }
    public void LoadNow()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "LoadNow");
    }
    public void Poll()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Poll");
    }
    public Color StatusColor(string s)
    {
        if (Inner == null) return default(Color);
        object __r = Mod.CallInstance(Inner, "StatusColor", s);
        if (__r == null) return default(Color);
        return (Color)__r;
    }
}

class NetInfo
{
    internal object Inner;
    public NetInfo() { }
    internal NetInfo(object inner) { Inner = inner; }
}

static class NetProbe
{
    public static Func<NetInfo> TestInfo { get { return Mod.Get<Func<NetInfo>>(Modules.Widgets, "NetProbe", "TestInfo", default(Func<NetInfo>)); } set { Mod.Set(Modules.Widgets, "NetProbe", "TestInfo", value); } }
    public static Regex HostRx { get { return Mod.Get<Regex>(Modules.Widgets, "NetProbe", "HostRx", default(Regex)); } }
    public static long Ping(string host)
    {
        object __r = Mod.Call(Modules.Widgets, "NetProbe", "Ping", host);
        if (__r == null) return default(long);
        return (long)__r;
    }
    public static NetInfo Info()
    {
        object __r = Mod.Call(Modules.Widgets, "NetProbe", "Info");
        if (__r == null) return default(NetInfo);
        return (NetInfo)__r;
    }
    public static void Stats(IList<long> h, out double avg, out int loss)
    {
        object[] __a = new object[] { h, 0, 0 };
        object __r = Mod.CallOut(Modules.Widgets, "NetProbe", "Stats", __a, null);
        avg = __a[1] == null ? default(double) : (double)__a[1];
        loss = __a[2] == null ? default(int) : (int)__a[2];
    }
    public static string Rate(double bytesPerSec)
    {
        object __r = Mod.Call(Modules.Widgets, "NetProbe", "Rate", bytesPerSec);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Link(long bps)
    {
        object __r = Mod.Call(Modules.Widgets, "NetProbe", "Link", bps);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

class FileItem
{
    internal object Inner;
    public FileItem() { }
    internal FileItem(object inner) { Inner = inner; }
}

static class DlFolder
{
    public static string DirOverride { get { return Mod.Get<string>(Modules.Widgets, "DlFolder", "DirOverride", default(string)); } set { Mod.Set(Modules.Widgets, "DlFolder", "DirOverride", value); } }
    public static string Dir()
    {
        object __r = Mod.Call(Modules.Widgets, "DlFolder", "Dir");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string[] skip { get { return Mod.Get<string[]>(Modules.Widgets, "DlFolder", "skip", default(string[])); } }
    public static List<FileItem> Recent(string dir, int max)
    {
        object __r = Mod.Call(Modules.Widgets, "DlFolder", "Recent", dir, max);
        if (__r == null) return default(List<FileItem>);
        return (List<FileItem>)__r;
    }
    public static string Size(long b)
    {
        object __r = Mod.Call(Modules.Widgets, "DlFolder", "Size", b);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Glyph(string name)
    {
        object __r = Mod.Call(Modules.Widgets, "DlFolder", "Glyph", name);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static Action<string> TestReveal { get { return Mod.Get<Action<string>>(Modules.Widgets, "DlFolder", "TestReveal", default(Action<string>)); } set { Mod.Set(Modules.Widgets, "DlFolder", "TestReveal", value); } }
    public static void Reveal(string path)
    {
        Mod.Call(Modules.Widgets, "DlFolder", "Reveal", path);
    }
    public static void OpenDir(string dir)
    {
        Mod.Call(Modules.Widgets, "DlFolder", "OpenDir", dir);
    }
}

static class Ago
{
    public static string Of(DateTime when, DateTime now)
    {
        object __r = Mod.Call(Modules.Widgets, "Ago", "Of", when, now);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

class BattItem
{
    internal object Inner;
    public BattItem() { }
    internal BattItem(object inner) { Inner = inner; }
}

static class Batteries
{
    public static Func<List<BattItem>> TestRead { get { return Mod.Get<Func<List<BattItem>>>(Modules.Widgets, "Batteries", "TestRead", default(Func<List<BattItem>>)); } set { Mod.Set(Modules.Widgets, "Batteries", "TestRead", value); } }
    public static DEVPROPKEY BattKey { get { return Mod.Get<DEVPROPKEY>(Modules.Widgets, "Batteries", "BattKey", default(DEVPROPKEY)); } }
    public static DEVPROPKEY NameKey { get { return Mod.Get<DEVPROPKEY>(Modules.Widgets, "Batteries", "NameKey", default(DEVPROPKEY)); } }
    public static DEVPROPKEY DescKey { get { return Mod.Get<DEVPROPKEY>(Modules.Widgets, "Batteries", "DescKey", default(DEVPROPKEY)); } }
    public static string KindOf(string name)
    {
        object __r = Mod.Call(Modules.Widgets, "Batteries", "KindOf", name);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Glyph(string kind)
    {
        object __r = Mod.Call(Modules.Widgets, "Batteries", "Glyph", kind);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static int XLevel(byte level)
    {
        object __r = Mod.Call(Modules.Widgets, "Batteries", "XLevel", level);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static List<BattItem> Read()
    {
        object __r = Mod.Call(Modules.Widgets, "Batteries", "Read");
        if (__r == null) return default(List<BattItem>);
        return (List<BattItem>)__r;
    }
    public static string Str(IntPtr set, ref SP_DEVINFO_DATA d, DEVPROPKEY key)
    {
        object[] __a = new object[] { set, d, key };
        object __r = Mod.CallOut(Modules.Widgets, "Batteries", "Str", __a, null);
        d = __a[1] == null ? default(SP_DEVINFO_DATA) : (SP_DEVINFO_DATA)__a[1];
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<BattItem> Bluetooth()
    {
        object __r = Mod.Call(Modules.Widgets, "Batteries", "Bluetooth");
        if (__r == null) return default(List<BattItem>);
        return (List<BattItem>)__r;
    }
    public static List<BattItem> Pads()
    {
        object __r = Mod.Call(Modules.Widgets, "Batteries", "Pads");
        if (__r == null) return default(List<BattItem>);
        return (List<BattItem>)__r;
    }
}

static class ScreenCap
{
    public static string DirOverride { get { return Mod.Get<string>(Modules.Widgets, "ScreenCap", "DirOverride", default(string)); } set { Mod.Set(Modules.Widgets, "ScreenCap", "DirOverride", value); } }
    public static Action<string> TestLaunch { get { return Mod.Get<Action<string>>(Modules.Widgets, "ScreenCap", "TestLaunch", default(Action<string>)); } set { Mod.Set(Modules.Widgets, "ScreenCap", "TestLaunch", value); } }
    public static string ShotsDir()
    {
        object __r = Mod.Call(Modules.Widgets, "ScreenCap", "ShotsDir");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string VideosDir()
    {
        object __r = Mod.Call(Modules.Widgets, "ScreenCap", "VideosDir");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string NewName(DateTime now)
    {
        object __r = Mod.Call(Modules.Widgets, "ScreenCap", "NewName", now);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Take(System.Drawing.Rectangle b)
    {
        object __r = Mod.Call(Modules.Widgets, "ScreenCap", "Take", b);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Launch(string what, string file, string args)
    {
        Mod.Call(Modules.Widgets, "ScreenCap", "Launch", what, file, args);
    }
    public static void Snip()
    {
        Mod.Call(Modules.Widgets, "ScreenCap", "Snip");
    }
    public static void Recorder()
    {
        Mod.Call(Modules.Widgets, "ScreenCap", "Recorder");
    }
    public static void Open(string path)
    {
        Mod.Call(Modules.Widgets, "ScreenCap", "Open", path);
    }
    public static List<FileItem> Recent(int max)
    {
        object __r = Mod.Call(Modules.Widgets, "ScreenCap", "Recent", max);
        if (__r == null) return default(List<FileItem>);
        return (List<FileItem>)__r;
    }
}

class OrefAlert
{
    internal object Inner;
    public OrefAlert() { }
    internal OrefAlert(object inner) { Inner = inner; }
}

static class Oref
{
    public const string Url = "https://www.oref.org.il/WarningMessages/alert/alerts.json";
    public static Func<string> TestFetch { get { return Mod.Get<Func<string>>(Modules.Widgets, "Oref", "TestFetch", default(Func<string>)); } set { Mod.Set(Modules.Widgets, "Oref", "TestFetch", value); } }
    public static string Fetch()
    {
        object __r = Mod.Call(Modules.Widgets, "Oref", "Fetch");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static OrefAlert Parse(string json)
    {
        object __r = Mod.Call(Modules.Widgets, "Oref", "Parse", json);
        if (__r == null) return default(OrefAlert);
        return (OrefAlert)__r;
    }
    public static List<string> Mine(string cfg)
    {
        object __r = Mod.Call(Modules.Widgets, "Oref", "Mine", cfg);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static bool Match(OrefAlert a, List<string> mine)
    {
        object __r = Mod.Call(Modules.Widgets, "Oref", "Match", a, mine);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
}

class AlertLoad
{
    internal object Inner;
    public AlertLoad() { }
    internal AlertLoad(object inner) { Inner = inner; }
}

static class AlertDir
{
    public static AlertSource[] All { get { return Mod.Get<AlertSource[]>(Modules.Widgets, "AlertDir", "All", default(AlertSource[])); } }
    public static string countryCache { get { return Mod.Get<string>(Modules.Widgets, "AlertDir", "countryCache", default(string)); } set { Mod.Set(Modules.Widgets, "AlertDir", "countryCache", value); } }
    public static DateTime countryAt { get { return Mod.Get<DateTime>(Modules.Widgets, "AlertDir", "countryAt", default(DateTime)); } set { Mod.Set(Modules.Widgets, "AlertDir", "countryAt", value); } }
    public static Func<string> TestCountry { get { return Mod.Get<Func<string>>(Modules.Widgets, "AlertDir", "TestCountry", default(Func<string>)); } set { Mod.Set(Modules.Widgets, "AlertDir", "TestCountry", value); } }
    public const string Ma = "https://feeds.meteoalarm.org/feeds/meteoalarm-legacy-atom-";
    public static string[] Europe { get { return Mod.Get<string[]>(Modules.Widgets, "AlertDir", "Europe", default(string[])); } }
    public static AlertSource S(string code, string kind, string url, string url2, string agency, string en, string he, int poll)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "S", code, kind, url, url2, agency, en, he, poll);
        if (__r == null) return default(AlertSource);
        return (AlertSource)__r;
    }
    public static AlertSource Find(string code)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Find", code);
        if (__r == null) return default(AlertSource);
        return (AlertSource)__r;
    }
    public static string NormIso(string s)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "NormIso", s);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Canon(string setting)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Canon", setting);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static AlertSource ForCountry(string iso)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ForCountry", iso);
        if (__r == null) return default(AlertSource);
        return (AlertSource)__r;
    }
    public static string RegionCode()
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "RegionCode");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string DetectCountry(bool allowIp)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "DetectCountry", allowIp);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static AlertSource Resolve(string setting, bool allowIp)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Resolve", setting, allowIp);
        if (__r == null) return default(AlertSource);
        return (AlertSource)__r;
    }
    public static string Fetch(AlertSource src, bool second)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Fetch", src, second);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Http(string url, string kind)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Http", url, kind);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string ReadCap(HttpWebRequest rq)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ReadCap", rq);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<OrefAlert> Load(AlertSource src)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Load", src);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static List<OrefAlert> Parse(AlertSource src, string body, bool second)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Parse", src, body, second);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static string Clip(string s, int max)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Clip", s, max);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static int RankOf(string sev, double mag)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "RankOf", sev, mag);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static OrefAlert Make(string id, string title, string desc, string sev, int rank)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Make", id, title, desc, sev, rank);
        if (__r == null) return default(OrefAlert);
        return (OrefAlert)__r;
    }
    public static void AddArea(OrefAlert a, string s)
    {
        Mod.Call(Modules.Widgets, "AlertDir", "AddArea", a, s);
    }
    public static void AddSplit(OrefAlert a, string blob, char sep)
    {
        Mod.Call(Modules.Widgets, "AlertDir", "AddSplit", a, blob, sep);
    }
    public static bool Dead(string status, string messageType)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Dead", status, messageType);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool EndedWord(string status)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "EndedWord", status);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static XmlDocument LoadXml(string b)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "LoadXml", b);
        if (__r == null) return default(XmlDocument);
        return (XmlDocument)__r;
    }
    public static string Txt(XmlNode n, string name)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Txt", n, name);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string AllTxt(XmlNode n, string name)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "AllTxt", n, name);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<OrefAlert> ParseNws(string b)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ParseNws", b);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static List<OrefAlert> ParseAtom(string b)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ParseAtom", b);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static List<OrefAlert> ParseEccc(string b)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ParseEccc", b);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static int Shindo(string maxi)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Shindo", maxi);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static List<OrefAlert> ParseJma(string b)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ParseJma", b);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static List<OrefAlert> ParseGeonet(string b)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ParseGeonet", b);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static List<OrefAlert> ParseHko(string b)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ParseHko", b);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static List<OrefAlert> ParseBmkg(string b)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ParseBmkg", b);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static bool On(object o)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "On", o);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string JoinArr(object o)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "JoinArr", o);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<OrefAlert> ParseInmet(string b)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ParseInmet", b);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static List<OrefAlert> ParseUsgs(string b)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ParseUsgs", b);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static List<OrefAlert> ParseItems(string b, bool gdacs)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "ParseItems", b, gdacs);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
    public static string SevWord(string title)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "SevWord", title);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static int Real(List<OrefAlert> all)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Real", all);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static int CountMatch(List<OrefAlert> all, List<string> mine)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "CountMatch", all, mine);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static List<OrefAlert> Relevant(List<OrefAlert> all, List<string> mine, bool keepUnmatched)
    {
        object __r = Mod.Call(Modules.Widgets, "AlertDir", "Relevant", all, mine, keepUnmatched);
        if (__r == null) return default(List<OrefAlert>);
        return (List<OrefAlert>)__r;
    }
}

static class DailyText
{
    public static string[][] Words { get { return Mod.Get<string[][]>(Modules.Widgets, "DailyText", "Words", default(string[][])); } }
    public static string[][] Quotes { get { return Mod.Get<string[][]>(Modules.Widgets, "DailyText", "Quotes", default(string[][])); } }
    public static int Index(DateTime day, int count, int salt)
    {
        object __r = Mod.Call(Modules.Widgets, "DailyText", "Index", day, count, salt);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static string[] Word(DateTime day)
    {
        object __r = Mod.Call(Modules.Widgets, "DailyText", "Word", day);
        if (__r == null) return default(string[]);
        return (string[])__r;
    }
    public static string[] Quote(DateTime day)
    {
        object __r = Mod.Call(Modules.Widgets, "DailyText", "Quote", day);
        if (__r == null) return default(string[]);
        return (string[])__r;
    }
}

static class HabitLog
{
    public static string Day(DateTime d)
    {
        object __r = Mod.Call(Modules.Widgets, "HabitLog", "Day", d);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool Done(List<string> log, string habit, DateTime day)
    {
        object __r = Mod.Call(Modules.Widgets, "HabitLog", "Done", log, habit, day);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<string> Toggle(List<string> log, string habit, DateTime day)
    {
        object __r = Mod.Call(Modules.Widgets, "HabitLog", "Toggle", log, habit, day);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static int Streak(List<string> log, string habit, DateTime today)
    {
        object __r = Mod.Call(Modules.Widgets, "HabitLog", "Streak", log, habit, today);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static List<string> Clean(IEnumerable<string> lines, int max, int len)
    {
        object __r = Mod.Call(Modules.Widgets, "HabitLog", "Clean", lines, max, len);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
}

static class RadioDir
{
    public static string Api { get { return Mod.Get<string>(Modules.Widgets, "RadioDir", "Api", default(string)); } set { Mod.Set(Modules.Widgets, "RadioDir", "Api", value); } }
    public static bool OkUrl(string u)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioDir", "OkUrl", u);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool CodecOk(string codec)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioDir", "CodecOk", codec);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<RadioStation> Parse(string json)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioDir", "Parse", json);
        if (__r == null) return default(List<RadioStation>);
        return (List<RadioStation>)__r;
    }
    public static List<RadioStation> Search(string q)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioDir", "Search", q);
        if (__r == null) return default(List<RadioStation>);
        return (List<RadioStation>)__r;
    }
    public static List<RadioStation> Popular(string country)
    {
        object __r = Mod.Call(Modules.Widgets, "RadioDir", "Popular", country);
        if (__r == null) return default(List<RadioStation>);
        return (List<RadioStation>)__r;
    }
}

class NewsItem
{
    internal object Inner;
    public NewsItem() { }
    internal NewsItem(object inner) { Inner = inner; }
}

static class News
{
    public static string[][] Feeds { get { return Mod.Get<string[][]>(Modules.Widgets, "News", "Feeds", default(string[][])); } }
    public static string DefaultFeed(string lang)
    {
        object __r = Mod.Call(Modules.Widgets, "News", "DefaultFeed", lang);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string NameOf(string url)
    {
        object __r = Mod.Call(Modules.Widgets, "News", "NameOf", url);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool OkUrl(string u)
    {
        object __r = Mod.Call(Modules.Widgets, "News", "OkUrl", u);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string Get(string url)
    {
        object __r = Mod.Call(Modules.Widgets, "News", "Get", url);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string ReadFeed(HttpWebRequest rq)
    {
        object __r = Mod.Call(Modules.Widgets, "News", "ReadFeed", rq);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Txt(XmlNode n, string name)
    {
        object __r = Mod.Call(Modules.Widgets, "News", "Txt", n, name);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<NewsItem> Parse(string xml, int max)
    {
        object __r = Mod.Call(Modules.Widgets, "News", "Parse", xml, max);
        if (__r == null) return default(List<NewsItem>);
        return (List<NewsItem>)__r;
    }
    public static DateTime Date(string s)
    {
        object __r = Mod.Call(Modules.Widgets, "News", "Date", s);
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static Action<string> TestOpen { get { return Mod.Get<Action<string>>(Modules.Widgets, "News", "TestOpen", default(Action<string>)); } set { Mod.Set(Modules.Widgets, "News", "TestOpen", value); } }
    public static void Open(string link)
    {
        Mod.Call(Modules.Widgets, "News", "Open", link);
    }
}

class CookRun
{
    internal object Inner;
    public CookRun() { }
    internal CookRun(object inner) { Inner = inner; }
}

static class Cooking
{
    public static string[][] Defaults { get { return Mod.Get<string[][]>(Modules.Widgets, "Cooking", "Defaults", default(string[][])); } }
    public static List<CookPreset> Presets(List<string> items)
    {
        object __r = Mod.Call(Modules.Widgets, "Cooking", "Presets", items);
        if (__r == null) return default(List<CookPreset>);
        return (List<CookPreset>)__r;
    }
    public static CookPreset ParseLine(string line)
    {
        object __r = Mod.Call(Modules.Widgets, "Cooking", "ParseLine", line);
        if (__r == null) return default(CookPreset);
        return (CookPreset)__r;
    }
    public static string Line(CookPreset p)
    {
        object __r = Mod.Call(Modules.Widgets, "Cooking", "Line", p);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Clock(TimeSpan t)
    {
        object __r = Mod.Call(Modules.Widgets, "Cooking", "Clock", t);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

class DcMember
{
    internal object Inner;
    public DcMember() { }
    internal DcMember(object inner) { Inner = inner; }
}

class DcServer
{
    internal object Inner;
    public DcServer() { }
    internal DcServer(object inner) { Inner = inner; }
}

static class DiscordInfo
{
    public static Func<bool> TestRunning { get { return Mod.Get<Func<bool>>(Modules.Widgets, "DiscordInfo", "TestRunning", default(Func<bool>)); } set { Mod.Set(Modules.Widgets, "DiscordInfo", "TestRunning", value); } }
    public static Regex IdRx { get { return Mod.Get<Regex>(Modules.Widgets, "DiscordInfo", "IdRx", default(Regex)); } }
    public static bool Running()
    {
        object __r = Mod.Call(Modules.Widgets, "DiscordInfo", "Running");
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool InCall()
    {
        object __r = Mod.Call(Modules.Widgets, "DiscordInfo", "InCall");
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string WidgetUrl(string id)
    {
        object __r = Mod.Call(Modules.Widgets, "DiscordInfo", "WidgetUrl", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static DcServer Parse(string json)
    {
        object __r = Mod.Call(Modules.Widgets, "DiscordInfo", "Parse", json);
        if (__r == null) return default(DcServer);
        return (DcServer)__r;
    }
    public static DcServer Server(string id, out string err)
    {
        object[] __a = new object[] { id, null };
        object __r = Mod.CallOut(Modules.Widgets, "DiscordInfo", "Server", __a, null);
        err = __a[1] == null ? default(string) : (string)__a[1];
        if (__r == null) return default(DcServer);
        return (DcServer)__r;
    }
}

class VdfNode
{
    internal object Inner;
    public VdfNode() { }
    internal VdfNode(object inner) { Inner = inner; }
    public VdfNode Node(string k)
    {
        if (Inner == null) return default(VdfNode);
        object __r = Mod.CallInstance(Inner, "Node", k);
        if (__r == null) return default(VdfNode);
        return (VdfNode)__r;
    }
    public string Str(string k)
    {
        if (Inner == null) return default(string);
        object __r = Mod.CallInstance(Inner, "Str", k);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public long Long(string k, long def)
    {
        if (Inner == null) return default(long);
        object __r = Mod.CallInstance(Inner, "Long", k, def);
        if (__r == null) return default(long);
        return (long)__r;
    }
    public VdfNode Path(params string[] keys)
    {
        if (Inner == null) return default(VdfNode);
        object __r = Mod.CallInstance(Inner, "Path", keys);
        if (__r == null) return default(VdfNode);
        return (VdfNode)__r;
    }
    public void Add(string k, object v)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Add", k, v);
    }
}

static class Vdf
{
    public static VdfNode Parse(string text)
    {
        object __r = Mod.Call(Modules.Games, "Vdf", "Parse", text);
        if (__r == null) return default(VdfNode);
        return (VdfNode)__r;
    }
    public static int Next(string s, ref int i, out string tok, out bool quoted)
    {
        object[] __a = new object[] { s, i, null, false };
        object __r = Mod.CallOut(Modules.Games, "Vdf", "Next", __a, null);
        i = __a[1] == null ? default(int) : (int)__a[1];
        tok = __a[2] == null ? default(string) : (string)__a[2];
        quoted = __a[3] == null ? default(bool) : (bool)__a[3];
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static VdfNode Load(string file)
    {
        object __r = Mod.Call(Modules.Games, "Vdf", "Load", file);
        if (__r == null) return default(VdfNode);
        return (VdfNode)__r;
    }
}

static class GameScan
{
    public static DateTime Epoch { get { return Mod.Get<DateTime>(Modules.Games, "GameScan", "Epoch", default(DateTime)); } }
    public static long Unix(DateTime utc)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "Unix", utc);
        if (__r == null) return default(long);
        return (long)__r;
    }
    public static DateTime FromUnix(long s)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "FromUnix", s);
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static Action<string> Log { get { return Mod.Get<Action<string>>(Modules.Games, "GameScan", "Log", default(Action<string>)); } set { Mod.Set(Modules.Games, "GameScan", "Log", value); } }
    public static string Norm(string p)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "Norm", p);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Join(string a, params string[] parts)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "Join", a, parts);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static long CreatedUnix(string dir)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "CreatedUnix", dir);
        if (__r == null) return default(long);
        return (long)__r;
    }
    public const long SteamId64Base = 76561197960265728L;
    public static HashSet<string> SteamTools { get { return Mod.Get<HashSet<string>>(Modules.Games, "GameScan", "SteamTools", default(HashSet<string>)); } }
    public static string[] SteamToolPrefixes { get { return Mod.Get<string[]>(Modules.Games, "GameScan", "SteamToolPrefixes", default(string[])); } }
    public static bool IsSteamTool(string appid, string name)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "IsSteamTool", appid, name);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<string> SteamLibraries(string steamRoot)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "SteamLibraries", steamRoot);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static string SteamActiveAccount(string steamRoot)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "SteamActiveAccount", steamRoot);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static GameInfo ParseAppManifest(VdfNode acf, string library)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "ParseAppManifest", acf, library);
        if (__r == null) return default(GameInfo);
        return (GameInfo)__r;
    }
    public static string[] ArtNames { get { return Mod.Get<string[]>(Modules.Games, "GameScan", "ArtNames", default(string[])); } }
    public static void FindSteamArt(string steamRoot, GameInfo g)
    {
        Mod.Call(Modules.Games, "GameScan", "FindSteamArt", steamRoot, g);
    }
    public static string FindNamed(string cache, string sub, string id, string name)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "FindNamed", cache, sub, id, name);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<GameInfo> ScanSteam(string steamRoot)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "ScanSteam", steamRoot);
        if (__r == null) return default(List<GameInfo>);
        return (List<GameInfo>)__r;
    }
    public static GameInfo ParseEpicItem(string json)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "ParseEpicItem", json);
        if (__r == null) return default(GameInfo);
        return (GameInfo)__r;
    }
    public static string EpicLaunchUri(string ns, string id, string app)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "EpicLaunchUri", ns, id, app);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<GameInfo> ScanEpic(string manifestsDir)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "ScanEpic", manifestsDir);
        if (__r == null) return default(List<GameInfo>);
        return (List<GameInfo>)__r;
    }
    public static string PublisherId(string publisher)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "PublisherId", publisher);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static GameInfo ParseMicrosoftGameConfig(string xml, string contentDir, string fallbackName)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "ParseMicrosoftGameConfig", xml, contentDir, fallbackName);
        if (__r == null) return default(GameInfo);
        return (GameInfo)__r;
    }
    public static List<GameInfo> ScanXbox(IEnumerable<string> xboxGamesRoots, IEnumerable<string> packageRoots)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "ScanXbox", xboxGamesRoots, packageRoots);
        if (__r == null) return default(List<GameInfo>);
        return (List<GameInfo>)__r;
    }
    public static string[] Fields { get { return Mod.Get<string[]>(Modules.Games, "GameScan", "Fields", default(string[])); } }
    public static string ToJson(List<GameInfo> games)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "ToJson", games);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<GameInfo> FromJson(string json)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "FromJson", json);
        if (__r == null) return default(List<GameInfo>);
        return (List<GameInfo>)__r;
    }
    public static List<GameInfo> FromObjects(List<object> l)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "FromObjects", l);
        if (__r == null) return default(List<GameInfo>);
        return (List<GameInfo>)__r;
    }
    public static string[] NotAGameName { get { return Mod.Get<string[]>(Modules.Games, "GameScan", "NotAGameName", default(string[])); } }
    public static string LauncherOfPublisher(UninstallEntry u)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "LauncherOfPublisher", u);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string CleanExe(string icon)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "CleanExe", icon);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static GameInfo ParseUninstallEntry(UninstallEntry u)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "ParseUninstallEntry", u);
        if (__r == null) return default(GameInfo);
        return (GameInfo)__r;
    }
    public static List<GameInfo> ScanUninstall(IEnumerable<UninstallEntry> entries, IList<GameInfo> already)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "ScanUninstall", entries, already);
        if (__r == null) return default(List<GameInfo>);
        return (List<GameInfo>)__r;
    }
    public static void ApplySteamIcons(IEnumerable<GameInfo> games, IEnumerable<UninstallEntry> entries)
    {
        Mod.Call(Modules.Games, "GameScan", "ApplySteamIcons", games, entries);
    }
    public static string StableId(string s)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "StableId", s);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static GameInfo ManualGame(string launchPath, string exe, string name)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "ManualGame", launchPath, exe, name);
        if (__r == null) return default(GameInfo);
        return (GameInfo)__r;
    }
    public static string Signature(List<GameInfo> games)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "Signature", games);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string[] NotGameExe { get { return Mod.Get<string[]>(Modules.Games, "GameScan", "NotGameExe", default(string[])); } }
    public static List<string> GuessExeNames(string installDir)
    {
        object __r = Mod.Call(Modules.Games, "GameScan", "GuessExeNames", installDir);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
}

class PlayTracker
{
    internal object Inner;
    public PlayTracker() { }
    internal PlayTracker(object inner) { Inner = inner; }
    public IEnumerable<string> Running { get { return Mod.GetInstance<IEnumerable<string>>(Inner, "Running", default(IEnumerable<string>)); } }
    public PlayRecord Get(string key)
    {
        if (Inner == null) return default(PlayRecord);
        object __r = Mod.CallInstance(Inner, "Get", key);
        if (__r == null) return default(PlayRecord);
        return (PlayRecord)__r;
    }
    public bool Tick(DateTime nowUtc, IEnumerable<string> running)
    {
        if (Inner == null) return default(bool);
        object __r = Mod.CallInstance(Inner, "Tick", nowUtc, running);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public bool TickCore(DateTime nowUtc, IEnumerable<string> running)
    {
        if (Inner == null) return default(bool);
        object __r = Mod.CallInstance(Inner, "TickCore", nowUtc, running);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public void Clear()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Clear");
    }
    public int Count { get { return Mod.GetInstance<int>(Inner, "Count", default(int)); } }
    public string ToJson()
    {
        if (Inner == null) return default(string);
        object __r = Mod.CallInstance(Inner, "ToJson");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public string ToJsonCore()
    {
        if (Inner == null) return default(string);
        object __r = Mod.CallInstance(Inner, "ToJsonCore");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public void Load(string json)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Load", json);
    }
    public void LoadCore(string json)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "LoadCore", json);
    }
}

class GameStats
{
    internal object Inner;
    public GameStats() { }
    internal GameStats(object inner) { Inner = inner; }
    public static GameStats Resolve(GameInfo g, PlayRecord tracked)
    {
        object __r = Mod.Call(Modules.Games, "GameStats", "Resolve", g, tracked);
        if (__r == null) return default(GameStats);
        return (GameStats)__r;
    }
    public static bool NeedsTracker(GameInfo g)
    {
        object __r = Mod.Call(Modules.Games, "GameStats", "NeedsTracker", g);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
}

static class GameProc
{
}

static class GameFmt
{
    public static string Relative(long unix, DateTime nowUtc, Func<string, string> tr)
    {
        object __r = Mod.Call(Modules.Games, "GameFmt", "Relative", unix, nowUtc, tr);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Playtime(long minutes, Func<string, string> tr)
    {
        object __r = Mod.Call(Modules.Games, "GameFmt", "Playtime", minutes, tr);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Size(long bytes)
    {
        object __r = Mod.Call(Modules.Games, "GameFmt", "Size", bytes);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

static class GameSortCore
{
    public const string ByName = "name", Recent = "recent";
    public static string Norm(string m)
    {
        object __r = Mod.Call(Modules.Games, "GameSortCore", "Norm", m);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static long LastOf(GameInfo g, PlayRecord tracked)
    {
        object __r = Mod.Call(Modules.Games, "GameSortCore", "LastOf", g, tracked);
        if (__r == null) return default(long);
        return (long)__r;
    }
    public static List<GameInfo> Apply(IEnumerable<GameInfo> list, string mode, Func<string, PlayRecord> tracked)
    {
        object __r = Mod.Call(Modules.Games, "GameSortCore", "Apply", list, mode, tracked);
        if (__r == null) return default(List<GameInfo>);
        return (List<GameInfo>)__r;
    }
}

static class GamesSelfTest
{
    public const string LibraryFoldersVdf = "\"libraryfolders\"\n{\n\t// comment line\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"{ROOT}\"\n\t\t\"label\"\t\t\"\"\n\t\t\"apps\"\n\t\t{\n\t\t\t\"730\"\t\t\"123\"\n\t\t}\n\t}\n\t\"1\"\n\t{\n\t\t\"path\"\t\t\"{LIB2}\"\n\t\t\"label\"\t\t\"Games \\\"SSD\\\"\"\n\t}\n}\n";
    public const string LibraryFoldersOld = "\"LibraryFolders\"\n{\n\t\"TimeNextStatsReport\"\t\t\"1700000000\"\n\t\"ContentStatsID\"\t\t\"-123\"\n\t\"1\"\t\t\"D:\\\\SteamLibrary\"\n}\n";
    public const string Manifest730 = "\"AppState\"\n{\n\t\"appid\"\t\t\"730\"\n\t\"Universe\"\t\t\"1\"\n\t\"name\"\t\t\"Counter-Strike 2\"\n\t\"StateFlags\"\t\t\"4\"\n\t\"installdir\"\t\t\"Counter-Strike Global Offensive\"\n\t\"LastUpdated\"\t\t\"1733900000\"\n\t\"SizeOnDisk\"\t\t\"35000000000\"\n\t\"UserConfig\"\n\t{\n\t\t\"language\"\t\t\"english\"\n\t}\n}\n";
    public const string ManifestRedist = "\"AppState\"\n{\n\t\"appid\"\t\t\"228980\"\n\t\"name\"\t\t\"Steamworks Common Redistributables\"\n\t\"StateFlags\"\t\t\"4\"\n\t\"installdir\"\t\t\"Steamworks Shared\"\n\t\"SizeOnDisk\"\t\t\"1000\"\n}\n";
    public const string ManifestProton = "\"AppState\"\n{\n\t\"appid\"\t\t\"2805730\"\n\t\"name\"\t\t\"Proton 9.0\"\n\t\"StateFlags\"\t\t\"4\"\n\t\"installdir\"\t\t\"Proton 9.0\"\n}\n";
    public const string ManifestDownloading = "\"AppState\"\n{\n\t\"appid\"\t\t\"1245620\"\n\t\"name\"\t\t\"ELDEN RING\"\n\t\"StateFlags\"\t\t\"1026\"\n\t\"installdir\"\t\t\"ELDEN RING\"\n}\n";
    public const string Manifest570 = "\"AppState\"\n{\n\t\"appid\"\t\t\"570\"\n\t\"name\"\t\t\"Dota 2\"\n\t\"StateFlags\"\t\t\"4\"\n\t\"installdir\"\t\t\"dota 2 beta\"\n\t\"LastUpdated\"\t\t\"1733000000\"\n\t\"SizeOnDisk\"\t\t\"60000000000\"\n}\n";
    public const string LoginUsers = "\"users\"\n{\n\t\"76561198000000001\"\n\t{\n\t\t\"AccountName\"\t\t\"old\"\n\t\t\"MostRecent\"\t\t\"0\"\n\t\t\"Timestamp\"\t\t\"1600000000\"\n\t}\n\t\"76561198000000002\"\n\t{\n\t\t\"AccountName\"\t\t\"main\"\n\t\t\"MostRecent\"\t\t\"1\"\n\t\t\"Timestamp\"\t\t\"1500000000\"\n\t}\n}\n";
    public const string LocalConfig = "\"UserLocalConfigStore\"\n{\n\t\"Software\"\n\t{\n\t\t\"Valve\"\n\t\t{\n\t\t\t\"Steam\"\n\t\t\t{\n\t\t\t\t\"apps\"\n\t\t\t\t{\n\t\t\t\t\t\"730\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"LastPlayed\"\t\t\"1734000000\"\n\t\t\t\t\t\t\"Playtime\"\t\t\"6150\"\n\t\t\t\t\t\t\"Playtime2wks\"\t\t\"90\"\n\t\t\t\t\t}\n\t\t\t\t\t\"440\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"cloud\"\t\t\"1\"\n\t\t\t\t\t}\n\t\t\t\t}\n\t\t\t}\n\t\t}\n\t}\n}\n";
    public const string EpicItem = "{\n\t\"FormatVersion\": 0,\n\t\"bIsIncompleteInstall\": false,\n\t\"LaunchExecutable\": \"FortniteGame/Binaries/Win64/FortniteLauncher.exe\",\n\t\"DisplayName\": \"Fortnite\",\n\t\"InstallLocation\": \"{EPICDIR}\",\n\t\"InstallSize\": 32212254720,\n\t\"AppName\": \"Fortnite\",\n\t\"MainGameAppName\": \"Fortnite\",\n\t\"CatalogNamespace\": \"fn\",\n\t\"CatalogItemId\": \"4fe75bbc5a674f4f9b356b5c90567da5\",\n\t\"AppCategories\": [\"public\", \"games\", \"applications\"]\n}\n";
    public const string EpicDlc = "{\"DisplayName\": \"Some DLC\", \"AppName\": \"DLC1\", \"MainGameAppName\": \"Fortnite\", \"InstallLocation\": \"C:\\\\x\", \"AppCategories\": [\"addons\"]}";
    public const string EpicIncomplete = "{\"DisplayName\": \"Half\", \"AppName\": \"Half\", \"bIsIncompleteInstall\": true, \"InstallLocation\": \"C:\\\\y\"}";
    public const string EpicEngine = "{\"DisplayName\": \"Unreal Engine\", \"AppName\": \"UE_5.3\", \"InstallLocation\": \"C:\\\\UE\", \"AppCategories\": [\"engines\"]}";
    public const string XboxConfig = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Game configVersion=\"1\">\n  <Identity Name=\"Microsoft.TestGame\" Publisher=\"CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US\" Version=\"1.0.0.0\"/>\n  <ExecutableList>\n    <Executable Name=\"Binaries\\TestGame.exe\" Id=\"Game\" TargetDeviceFamily=\"PC\"/>\n  </ExecutableList>\n  <ShellVisuals DefaultDisplayName=\"Test Game\" PublisherDisplayName=\"Microsoft\" Square150x150Logo=\"Logo150.png\" SplashScreenImage=\"Splash.png\"/>\n  <StoreId>9TESTGAME01</StoreId>\n</Game>\n";
    public static string W(string dir, string rel, string text)
    {
        object __r = Mod.Call(Modules.Games, "GamesSelfTest", "W", dir, rel, text);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string J(string p)
    {
        object __r = Mod.Call(Modules.Games, "GamesSelfTest", "J", p);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static GameSources MakeFixture(string root)
    {
        object __r = Mod.Call(Modules.Games, "GamesSelfTest", "MakeFixture", root);
        if (__r == null) return default(GameSources);
        return (GameSources)__r;
    }
    public static void Run(Action<string, bool> chk, string tmp)
    {
        Mod.Call(Modules.Games, "GamesSelfTest", "Run", chk, tmp);
    }
    public static UninstallEntry U(string key, string name, string pub, string loc, string icon, string un)
    {
        object __r = Mod.Call(Modules.Games, "GamesSelfTest", "U", key, name, pub, loc, icon, un);
        if (__r == null) return default(UninstallEntry);
        return (UninstallEntry)__r;
    }
    public static void RunExtras(Action<string, bool> chk, string tmp)
    {
        Mod.Call(Modules.Games, "GamesSelfTest", "RunExtras", chk, tmp);
    }
    public static void RunV4(Action<string, bool> chk, string tmp)
    {
        Mod.Call(Modules.Games, "GamesSelfTest", "RunV4", chk, tmp);
    }
}

static class GamesHost
{
    public const string Id = "deskpods-games";
    public const string Scheme = "deskpods-game:";
    public static bool IsGames(FolderCfg c) { return c != null && c.id == Id; }
    public static bool IsGamePath(string p) { return p != null && p.StartsWith(Scheme, StringComparison.Ordinal); }
    public static string KeyOf(string p) { return IsGamePath(p) ? p.Substring(Scheme.Length) : null; }
    public static string DataDir { get { return Mod.Get<string>(Modules.Games, "GamesHost", "DataDir", default(string)); } }
    public static List<string> Diag { get { return Mod.Get<List<string>>(Modules.Games, "GamesHost", "Diag", default(List<string>)); } }
    public static GamesEngine engine { get { return Mod.Get<GamesEngine>(Modules.Games, "GamesHost", "engine", default(GamesEngine)); } set { Mod.Set(Modules.Games, "GamesHost", "engine", value); } }
    public static HostApp host { get { return Mod.Get<HostApp>(Modules.Games, "GamesHost", "host", default(HostApp)); } set { Mod.Set(Modules.Games, "GamesHost", "host", value); } }
    public static bool HasEngine { get { return Mod.Get<bool>(Modules.Games, "GamesHost", "HasEngine", default(bool)); } }
    public static GamesEngine Engine
    {
        get
        {
            object inner = Mod.Get(Modules.Games, "GamesHost", "Engine");
            return inner == null ? null : new GamesEngine(inner);
        }
    }
    public static void Attach(HostApp h)
    {
        Mod.Call(Modules.Games, "GamesHost", "Attach", h);
    }
    public static void Apply(bool on)
    {
        Mod.Call(Modules.Games, "GamesHost", "Apply", on);
    }
    public static bool ConfirmOff(Window owner)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "ConfirmOff", owner);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool TurnOff(Window owner)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "TurnOff", owner);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void Open(string path)
    {
        Mod.Call(Modules.Games, "GamesHost", "Open", path);
    }
    public static string SortMode()
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "SortMode");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void SetSort(string mode)
    {
        Mod.Call(Modules.Games, "GamesHost", "SetSort", mode);
    }
    public static List<MItem> SortItems()
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "SortItems");
        if (__r == null) return default(List<MItem>);
        return (List<MItem>)__r;
    }
    public static void SetNoDetails(bool v)
    {
        Mod.Call(Modules.Games, "GamesHost", "SetNoDetails", v);
    }
    public static string AddFromFile(string file)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "AddFromFile", file);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string LauncherLabel(GameInfo g)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "LauncherLabel", g);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void DeleteSavedLook()
    {
        Mod.Call(Modules.Games, "GamesHost", "DeleteSavedLook");
    }
    public static void ArtSettingChanged(bool on)
    {
        Mod.Call(Modules.Games, "GamesHost", "ArtSettingChanged", on);
    }
    public static void Rescan()
    {
        Mod.Call(Modules.Games, "GamesHost", "Rescan");
    }
    public static void OnFolderOpened()
    {
        Mod.Call(Modules.Games, "GamesHost", "OnFolderOpened");
    }
    public static FolderCfg BuildCfg(List<GameInfo> games)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "BuildCfg", games);
        if (__r == null) return default(FolderCfg);
        return (FolderCfg)__r;
    }
    public static AppCfg ToApp(GameInfo g)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "ToApp", g);
        if (__r == null) return default(AppCfg);
        return (AppCfg)__r;
    }
    public static GameInfo Find(string path)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "Find", path);
        if (__r == null) return default(GameInfo);
        return (GameInfo)__r;
    }
    public static GameSources DetectSources()
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "DetectSources");
        if (__r == null) return default(GameSources);
        return (GameSources)__r;
    }
    public static List<UninstallEntry> ReadUninstall()
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "ReadUninstall");
        if (__r == null) return default(List<UninstallEntry>);
        return (List<UninstallEntry>)__r;
    }
    public static void LearnLauncherIcons(GameSources s)
    {
        Mod.Call(Modules.Games, "GamesHost", "LearnLauncherIcons", s);
    }
    public static string LauncherIcon(string launcher)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "LauncherIcon", launcher);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<string> GamingRoots(string driveRoot)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "GamingRoots", driveRoot);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static string ProcPath(int pid)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "ProcPath", pid);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<string> AllProcessPaths()
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "AllProcessPaths");
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static HashSet<string> triedArt { get { return Mod.Get<HashSet<string>>(Modules.Games, "GamesHost", "triedArt", default(HashSet<string>)); } }
    public static void Decorate(GameInfo g, GamesEngine e)
    {
        Mod.Call(Modules.Games, "GamesHost", "Decorate", g, e);
    }
    public static void CleanTiles(List<GameInfo> games, GamesEngine e)
    {
        Mod.Call(Modules.Games, "GamesHost", "CleanTiles", games, e);
    }
    public static string Download(string appid, string remote, string dir, string kind, GamesEngine e)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "Download", appid, remote, dir, kind, e);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Hash(string s)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "Hash", s);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static int ImageWidth(string f)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "ImageWidth", f);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static System.Drawing.Image LoadImage(string f)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "LoadImage", f);
        if (__r == null) return default(System.Drawing.Image);
        return (System.Drawing.Image)__r;
    }
    public static System.Drawing.Drawing2D.GraphicsPath Rounded(System.Drawing.RectangleF r, float rad)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "Rounded", r, rad);
        if (__r == null) return default(System.Drawing.Drawing2D.GraphicsPath);
        return (System.Drawing.Drawing2D.GraphicsPath)__r;
    }
    public static System.Drawing.Color NameColor(string name, int shift)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "NameColor", name, shift);
        if (__r == null) return default(System.Drawing.Color);
        return (System.Drawing.Color)__r;
    }
    public static System.Drawing.Bitmap ExtractIcon(string file, int size)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "ExtractIcon", file, size);
        if (__r == null) return default(System.Drawing.Bitmap);
        return (System.Drawing.Bitmap)__r;
    }
    public static string[] NotMainExe { get { return Mod.Get<string[]>(Modules.Games, "GamesHost", "NotMainExe", default(string[])); } }
    public static List<string> GuessMainExes(GameInfo g)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "GuessMainExes", g);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static List<string> IconCandidates(GameInfo g)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "IconCandidates", g);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static void Card(System.Drawing.Graphics gr, System.Drawing.RectangleF card, string name)
    {
        Mod.Call(Modules.Games, "GamesHost", "Card", gr, card, name);
    }
    public static void Initial(System.Drawing.Graphics gr, System.Drawing.RectangleF box, string name, float px)
    {
        Mod.Call(Modules.Games, "GamesHost", "Initial", gr, box, name, px);
    }
    public static void Fit(System.Drawing.Graphics gr, System.Drawing.Image img, System.Drawing.RectangleF box)
    {
        Mod.Call(Modules.Games, "GamesHost", "Fit", gr, img, box);
    }
    public static void Cover(System.Drawing.Graphics gr, System.Drawing.Image img, System.Drawing.RectangleF box)
    {
        Mod.Call(Modules.Games, "GamesHost", "Cover", gr, img, box);
    }
    public static string TileKind { get { return Mod.Get<string>(Modules.Games, "GamesHost", "TileKind", default(string)); } set { Mod.Set(Modules.Games, "GamesHost", "TileKind", value); } }
    public static string MakeTile(GameInfo g, string dir)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "MakeTile", g, dir);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void ShowDetails(string path)
    {
        Mod.Call(Modules.Games, "GamesHost", "ShowDetails", path);
    }
    public static void Play(GameInfo g)
    {
        Mod.Call(Modules.Games, "GamesHost", "Play", g);
    }
    public static void OpenUri(string uri)
    {
        Mod.Call(Modules.Games, "GamesHost", "OpenUri", uri);
    }
    public static void OpenFolder(string dir)
    {
        Mod.Call(Modules.Games, "GamesHost", "OpenFolder", dir);
    }
    public static string ScreenshotsOf(GameInfo g)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "ScreenshotsOf", g);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static long DirSize(string dir, int maxFiles)
    {
        object __r = Mod.Call(Modules.Games, "GamesHost", "DirSize", dir, maxFiles);
        if (__r == null) return default(long);
        return (long)__r;
    }
    public static string[] LangKeys { get { return Mod.Get<string[]>(Modules.Games, "GamesHost", "LangKeys", default(string[])); } }
}

static class AppSearch
{
    public const string ScopeSettings = "settings";
    public const string ScopeWidgets = "widgets";
    public const string ScopeFolders = "folders";
    public const string ScopeStore = "store";
    public static bool IsBlank(string q) { return string.IsNullOrEmpty(q) || q.Trim().Length == 0; }
    public static bool IsFindChord(Key key, ModifierKeys mods)
    {
        if (key != Key.F) return false;
        if ((mods & ModifierKeys.Control) == 0) return false;
        if ((mods & ModifierKeys.Alt) != 0) return false;
        return true;
    }
    public static bool Contains(string hay, string needle)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "Contains", hay, needle);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool Hits(string query, IEnumerable<string> fields)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "Hits", query, fields);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static int BandOf(string query, IEnumerable<string> names, IEnumerable<string> others)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "BandOf", query, names, others);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static int BandOf(string query, AppSearchHit h)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "BandOf", query, h);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static bool Similar(string query, IEnumerable<string> fields)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "Similar", query, fields);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<string> Words(string s)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "Words", s);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static void FlushWord(List<string> r, StringBuilder sb)
    {
        Mod.Call(Modules.Search, "AppSearch", "FlushWord", r, sb);
    }
    public static bool WordClose(string a, string b)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "WordClose", a, b);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool EditAtMost(string a, string b, int max)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "EditAtMost", a, b, max);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void RankInto(int band, AppSearchHit hit, List<AppSearchHit> names, List<AppSearchHit> others)
    {
        Mod.Call(Modules.Search, "AppSearch", "RankInto", band, hit, names, others);
    }
    public static List<AppSearchHit> JoinBands(List<AppSearchHit> names, List<AppSearchHit> others)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "JoinBands", names, others);
        if (__r == null) return default(List<AppSearchHit>);
        return (List<AppSearchHit>)__r;
    }
    public static string mapLang { get { return Mod.Get<string>(Modules.Search, "AppSearch", "mapLang", default(string)); } set { Mod.Set(Modules.Search, "AppSearch", "mapLang", value); } }
    public static void EnsureMap()
    {
        Mod.Call(Modules.Search, "AppSearch", "EnsureMap");
    }
    public static string EnglishOf(string shown)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "EnglishOf", shown);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string LongestKey(string shown, bool prefixOnly)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "LongestKey", shown, prefixOnly);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Add(List<string> list, string s)
    {
        Mod.Call(Modules.Search, "AppSearch", "Add", list, s);
    }
    public static void AddKey(List<string> list, string key)
    {
        Mod.Call(Modules.Search, "AppSearch", "AddKey", list, key);
    }
    public static void AddTranslations(List<string> list, string shown)
    {
        Mod.Call(Modules.Search, "AppSearch", "AddTranslations", list, shown);
    }
    public static void WidgetParts(string kind, List<string> names, List<string> others)
    {
        Mod.Call(Modules.Search, "AppSearch", "WidgetParts", kind, names, others);
    }
    public static List<string> WidgetFields(string kind)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "WidgetFields", kind);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static int WidgetBand(string kind, string query)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "WidgetBand", kind, query);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static void StoreParts(StoreItem it, List<string> names, List<string> others)
    {
        Mod.Call(Modules.Search, "AppSearch", "StoreParts", it, names, others);
    }
    public static List<string> StoreFields(StoreItem it)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "StoreFields", it);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static int StoreBand(StoreItem it, string query)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "StoreBand", it, query);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static List<StoreItem> FilterStore(IEnumerable<StoreItem> items, string query)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "FilterStore", items, query);
        if (__r == null) return default(List<StoreItem>);
        return (List<StoreItem>)__r;
    }
    public static List<AppSearchHit> MineHits(string query, IEnumerable<string> keys)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "MineHits", query, keys);
        if (__r == null) return default(List<AppSearchHit>);
        return (List<AppSearchHit>)__r;
    }
    public static bool FolderHit(FolderCfg f, string query, List<string> matchedApps)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "FolderHit", f, query, matchedApps);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static int FolderBand(FolderCfg f, string query)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "FolderBand", f, query);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static List<int> VisibleApps(FolderCfg f, string query)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "VisibleApps", f, query);
        if (__r == null) return default(List<int>);
        return (List<int>)__r;
    }
    public static List<AppSearchHit> FolderHits(string query, IEnumerable<FolderCfg> folders)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "FolderHits", query, folders);
        if (__r == null) return default(List<AppSearchHit>);
        return (List<AppSearchHit>)__r;
    }
    public static string DescNear(TextBlock title)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "DescNear", title);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<AppSearchHit> Harvest(DependencyObject root, int tab, string tabTitle)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "Harvest", root, tab, tabTitle);
        if (__r == null) return default(List<AppSearchHit>);
        return (List<AppSearchHit>)__r;
    }
    public static void Walk(DependencyObject d, HarvestState st)
    {
        Mod.Call(Modules.Search, "AppSearch", "Walk", d, st);
    }
    public static void AddHit(HarvestState st, string title, string desc)
    {
        Mod.Call(Modules.Search, "AppSearch", "AddHit", st, title, desc);
    }
    public static List<AppSearchHit> Match(IList<AppSearchHit> hits, string query)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "Match", hits, query);
        if (__r == null) return default(List<AppSearchHit>);
        return (List<AppSearchHit>)__r;
    }
    public static List<AppSearchHit> Global(string query, IList<AppSearchHit> settings, IEnumerable<string> mineKeys, IEnumerable<FolderCfg> folders)
    {
        object __r = Mod.Call(Modules.Search, "AppSearch", "Global", query, settings, mineKeys, folders);
        if (__r == null) return default(List<AppSearchHit>);
        return (List<AppSearchHit>)__r;
    }
}

static class SearchLang
{
    public static string[] KeysForTest { get { return Mod.Get<string[]>(Modules.Search, "SearchLang", "KeysForTest", default(string[])); } }
    public static void Add(Dictionary<string, string[]> tr)
    {
        Mod.Call(Modules.Search, "SearchLang", "Add", tr);
    }
}

static class SearchSelfTest
{
    public static void Pump(int ms)
    {
        Mod.Call(Modules.Search, "SearchSelfTest", "Pump", ms);
    }
    public static void WalkLabels(DependencyObject d, List<string> labels)
    {
        Mod.Call(Modules.Search, "SearchSelfTest", "WalkLabels", d, labels);
    }
    public static FrameworkElement FindTag(DependencyObject d, string tag)
    {
        object __r = Mod.Call(Modules.Search, "SearchSelfTest", "FindTag", d, tag);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public static TextBox FindBox(DependencyObject d, string tag)
    {
        object __r = Mod.Call(Modules.Search, "SearchSelfTest", "FindBox", d, tag);
        if (__r == null) return default(TextBox);
        return (TextBox)__r;
    }
    public static int CountPrefix(DependencyObject d, string prefix)
    {
        object __r = Mod.Call(Modules.Search, "SearchSelfTest", "CountPrefix", d, prefix);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static string Short(string s)
    {
        object __r = Mod.Call(Modules.Search, "SearchSelfTest", "Short", s);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Run(Action<string, bool> chk)
    {
        Mod.Call(Modules.Search, "SearchSelfTest", "Run", chk);
    }
    public static bool FindBoxText(DependencyObject d, string text)
    {
        object __r = Mod.Call(Modules.Search, "SearchSelfTest", "FindBoxText", d, text);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void NoteCatHeight(ManagerWindow w, string id, List<double> seen)
    {
        Mod.Call(Modules.Search, "SearchSelfTest", "NoteCatHeight", w, id, seen);
    }
    public static List<double> SampleCatHeight(ManagerWindow w, string id)
    {
        object __r = Mod.Call(Modules.Search, "SearchSelfTest", "SampleCatHeight", w, id);
        if (__r == null) return default(List<double>);
        return (List<double>)__r;
    }
    public static bool HeightMoved(IList<double> seen, bool opening)
    {
        object __r = Mod.Call(Modules.Search, "SearchSelfTest", "HeightMoved", seen, opening);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void KeepPageScroll(ManagerWindow w, FrameworkElement click, Action<string, bool> chk, string name)
    {
        Mod.Call(Modules.Search, "SearchSelfTest", "KeepPageScroll", w, click, chk, name);
    }
    public static Button FindButton(DependencyObject d, string text)
    {
        object __r = Mod.Call(Modules.Search, "SearchSelfTest", "FindButton", d, text);
        if (__r == null) return default(Button);
        return (Button)__r;
    }
    public static void Click(FrameworkElement el)
    {
        Mod.Call(Modules.Search, "SearchSelfTest", "Click", el);
    }
}

static class LockedDesk
{
    public const string VaultSub = ".deskpods-vault";
    public const string BusyName = ".deskpods-busy";
    public static string BackupRoot { get { return Mod.Get<string>(Modules.Locked, "LockedDesk", "BackupRoot", default(string)); } set { Mod.Set(Modules.Locked, "LockedDesk", "BackupRoot", value); } }
    public static object gate { get { return Mod.Get<object>(Modules.Locked, "LockedDesk", "gate", default(object)); } }
    public static DateTime lastScan { get { return Mod.Get<DateTime>(Modules.Locked, "LockedDesk", "lastScan", default(DateTime)); } set { Mod.Set(Modules.Locked, "LockedDesk", "lastScan", value); } }
    public static List<string> Log { get { return Mod.Get<List<string>>(Modules.Locked, "LockedDesk", "Log", default(List<string>)); } }
    public static void Note(string s)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "Note", s);
    }
    public static string DeskDirOf(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedDesk", "DeskDirOf", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Forget(string id)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "Forget", id);
    }
    public static string VaultDirOf(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedDesk", "VaultDirOf", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Ensure(FolderCfg c, bool create)
    {
        object __r = Mod.Call(Modules.Locked, "LockedDesk", "Ensure", c, create);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Hide(string p)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "Hide", p);
    }
    public static string Sha(string f)
    {
        object __r = Mod.Call(Modules.Locked, "LockedDesk", "Sha", f);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void CopyDir(string from, string to)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "CopyDir", from, to);
    }
    public static bool SameTree(string a, string b)
    {
        object __r = Mod.Call(Modules.Locked, "LockedDesk", "SameTree", a, b);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void MoveVault(string id, string old, string dest)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "MoveVault", id, old, dest);
    }
    public static void MigrateAll()
    {
        Mod.Call(Modules.Locked, "LockedDesk", "MigrateAll");
    }
    public static bool Follow(FolderCfg c, out bool changed)
    {
        object[] __a = new object[] { c, false };
        object __r = Mod.CallOut(Modules.Locked, "LockedDesk", "Follow", __a, null);
        changed = __a[1] == null ? default(bool) : (bool)__a[1];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void RemoveDir(string id)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "RemoveDir", id);
    }
    public static void SetBusy(string id, bool on)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "SetBusy", id, on);
    }
    public static bool IsBusy(string dir)
    {
        object __r = Mod.Call(Modules.Locked, "LockedDesk", "IsBusy", dir);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<string> Inbox(string dir)
    {
        object __r = Mod.Call(Modules.Locked, "LockedDesk", "Inbox", dir);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static List<string> Inbox(string dir, bool ignoreBusy)
    {
        object __r = Mod.Call(Modules.Locked, "LockedDesk", "Inbox", dir, ignoreBusy);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static bool Ready(string p)
    {
        object __r = Mod.Call(Modules.Locked, "LockedDesk", "Ready", p);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static FileSystemWatcher fw { get { return Mod.Get<FileSystemWatcher>(Modules.Locked, "LockedDesk", "fw", default(FileSystemWatcher)); } set { Mod.Set(Modules.Locked, "LockedDesk", "fw", value); } }
    public static Dispatcher disp { get { return Mod.Get<Dispatcher>(Modules.Locked, "LockedDesk", "disp", default(Dispatcher)); } set { Mod.Set(Modules.Locked, "LockedDesk", "disp", value); } }
    public static DispatcherTimer deb { get { return Mod.Get<DispatcherTimer>(Modules.Locked, "LockedDesk", "deb", default(DispatcherTimer)); } set { Mod.Set(Modules.Locked, "LockedDesk", "deb", value); } }
    public static HashSet<string> pending { get { return Mod.Get<HashSet<string>>(Modules.Locked, "LockedDesk", "pending", default(HashSet<string>)); } }
    public static void Watch(Dispatcher d)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "Watch", d);
    }
    public static void Hit(string path)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "Hit", path);
    }
    public static void Queue(string id)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "Queue", id);
    }
    public static void Process(string id)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "Process", id);
    }
    public static void EncryptInto(Window owner, string id, string[] paths, string askMsg, Action onDeclined)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "EncryptInto", owner, id, paths, askMsg, onDeclined);
    }
    public static List<string> Contents(string dir)
    {
        object __r = Mod.Call(Modules.Locked, "LockedDesk", "Contents", dir);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static List<AppCfg> LockDirCore(FolderCfg c, string dir, string pw, out string err, out List<string> left, out string backup)
    {
        object[] __a = new object[] { c, dir, pw, null, null, null };
        object __r = Mod.CallOut(Modules.Locked, "LockedDesk", "LockDirCore", __a, null);
        err = __a[3] == null ? default(string) : (string)__a[3];
        left = __a[4] == null ? default(List<string>) : (List<string>)__a[4];
        backup = __a[5] == null ? default(string) : (string)__a[5];
        if (__r == null) return default(List<AppCfg>);
        return (List<AppCfg>)__r;
    }
    public static void StopWatch()
    {
        Mod.Call(Modules.Locked, "LockedDesk", "StopWatch");
    }
    public static void Toast(string text)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "Toast", text);
    }
    public static string[] KeysForTest { get { return Mod.Get<string[]>(Modules.Locked, "LockedDesk", "KeysForTest", default(string[])); } }
    public static void AddLang(Dictionary<string, string[]> tr)
    {
        Mod.Call(Modules.Locked, "LockedDesk", "AddLang", tr);
    }
}

static class LockedDeskTest
{
    public static void Run(Action<string, bool> chk, string tmp)
    {
        Mod.Call(Modules.Locked, "LockedDeskTest", "Run", chk, tmp);
    }
}

static class LockedLang
{
    public static string[] KeysForTest { get { return Mod.Get<string[]>(Modules.Locked, "LockedLang", "KeysForTest", default(string[])); } }
    public static void Add(Dictionary<string, string[]> tr)
    {
        Mod.Call(Modules.Locked, "LockedLang", "Add", tr);
    }
}

static class LockedSelfTest
{
    public static string Hex(byte[] b)
    {
        object __r = Mod.Call(Modules.Locked, "LockedSelfTest", "Hex", b);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool Throws(Action a)
    {
        object __r = Mod.Call(Modules.Locked, "LockedSelfTest", "Throws", a);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string Blob(string id, AppCfg a)
    {
        object __r = Mod.Call(Modules.Locked, "LockedSelfTest", "Blob", id, a);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Flip(string path, long at)
    {
        Mod.Call(Modules.Locked, "LockedSelfTest", "Flip", path, at);
    }
    public static string AttachAnd(FolderCfg f, string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedSelfTest", "AttachAnd", f, id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Run(Action<string, bool> chk, string tmp)
    {
        Mod.Call(Modules.Locked, "LockedSelfTest", "Run", chk, tmp);
    }
    public static int Cli(string[] a)
    {
        object __r = Mod.Call(Modules.Locked, "LockedSelfTest", "Cli", a);
        if (__r == null) return default(int);
        return (int)__r;
    }
}

static class LockedUi
{
    public const string WarnTitle = "לפני שיוצרים תיקייה נעולה";
    public const string WarnText = "הסיסמה לא נשמרת בשום מקום ולא מגובה לשום ענן. הכול מוצפן רק על המחשב הזה.\nאם תשכח את הסיסמה, אי אפשר יהיה לשחזר את מה שבתיקייה: לא אתה, לא DeskPods ולא אף אחד אחר. זה באחריותך בלבד.";
    public static string AccentHex()
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "AccentHex");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static ResourceDictionary Res()
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "Res");
        if (__r == null) return default(ResourceDictionary);
        return (ResourceDictionary)__r;
    }
    public static TextBlock Label(string t)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "Label", t);
        if (__r == null) return default(TextBlock);
        return (TextBlock)__r;
    }
    public static PasswordBox Pw()
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "Pw");
        if (__r == null) return default(PasswordBox);
        return (PasswordBox)__r;
    }
    public static TextBlock ErrorLine()
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "ErrorLine");
        if (__r == null) return default(TextBlock);
        return (TextBlock)__r;
    }
    public static CheckBox Check(string text, bool on)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "Check", text, on);
        if (__r == null) return default(CheckBox);
        return (CheckBox)__r;
    }
    public static StackPanel Panel()
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "Panel");
        if (__r == null) return default(StackPanel);
        return (StackPanel)__r;
    }
    public static IntPtr Hwnd(Window w)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "Hwnd", w);
        if (__r == null) return default(IntPtr);
        return (IntPtr)__r;
    }
    public static bool HelloOffered()
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "HelloOffered");
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool Warn(Window owner)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "Warn", owner);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool WarnBox(Window owner, string title, string text, bool skip, Action setSkip)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "WarnBox", owner, title, text, skip, setSkip);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static FolderCfg Create(Window owner, bool hasPos, double px, double py)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "Create", owner, hasPos, px, py);
        if (__r == null) return default(FolderCfg);
        return (FolderCfg)__r;
    }
    public static int fails { get { return Mod.Get<int>(Modules.Locked, "LockedUi", "fails", default(int)); } set { Mod.Set(Modules.Locked, "LockedUi", "fails", value); } }
    public static DateTime waitUntil { get { return Mod.Get<DateTime>(Modules.Locked, "LockedUi", "waitUntil", default(DateTime)); } set { Mod.Set(Modules.Locked, "LockedUi", "waitUntil", value); } }
    public static bool Unlock(Window owner, FolderCfg f)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "Unlock", owner, f);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool Unlock(Window owner, FolderCfg f, string msg)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "Unlock", owner, f, msg);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string AskPassword(Window owner, FolderCfg f, string title, string msg, string okText, bool danger)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "AskPassword", owner, f, title, msg, okText, danger);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool ChangePassword(Window owner, FolderCfg f)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "ChangePassword", owner, f);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void ToggleHello(Window owner, FolderCfg f)
    {
        Mod.Call(Modules.Locked, "LockedUi", "ToggleHello", owner, f);
    }
    public static bool RemoveLock(Window owner, FolderCfg f)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "RemoveLock", owner, f);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool LockExisting(Window owner, FolderCfg f)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "LockExisting", owner, f);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool CanDelete(Window owner, FolderCfg f)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "CanDelete", owner, f);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void AddSettingsItems(List<MItem> list, FolderCfg f, Window owner, Action before, Action<bool> done)
    {
        Mod.Call(Modules.Locked, "LockedUi", "AddSettingsItems", list, f, owner, before, done);
    }
    public static FrameworkElement ManagerCard(Window owner, FolderCfg f, ResourceDictionary rd, Color accent, Action<bool> changed)
    {
        object __r = Mod.Call(Modules.Locked, "LockedUi", "ManagerCard", owner, f, rd, accent, changed);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
}

static class VaultCrypto
{
    public const int KeyLen = 32, NonceLen = 12, TagLen = 16, SaltLen = 16, Chunk = 1 << 20;
    public const int DefaultIter = 600000;
    public const int TagMismatch = unchecked((int)0xC000A002);
    public static object gate { get { return Mod.Get<object>(Modules.Locked, "VaultCrypto", "gate", default(object)); } }
    public static RandomNumberGenerator rng { get { return Mod.Get<RandomNumberGenerator>(Modules.Locked, "VaultCrypto", "rng", default(RandomNumberGenerator)); } }
    public static void Check(int st, string what)
    {
        Mod.Call(Modules.Locked, "VaultCrypto", "Check", st, what);
    }
    public static IntPtr Gcm()
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "Gcm");
        if (__r == null) return default(IntPtr);
        return (IntPtr)__r;
    }
    public static IntPtr Hmac()
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "Hmac");
        if (__r == null) return default(IntPtr);
        return (IntPtr)__r;
    }
    public static byte[] Random(int n)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "Random", n);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static string NewId()
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "NewId");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Hex(byte[] b)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "Hex", b);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Wipe(byte[] b)
    {
        Mod.Call(Modules.Locked, "VaultCrypto", "Wipe", b);
    }
    public static byte[] Pbkdf2(string password, byte[] salt, int iter)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "Pbkdf2", password, salt, iter);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static byte[] Run(bool enc, byte[] key, byte[] nonce, byte[] input, int len, byte[] aad, byte[] tag)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "Run", enc, key, nonce, input, len, aad, tag);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static byte[] EncryptRaw(byte[] key, byte[] nonce, byte[] plain, byte[] aad, byte[] tag)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "EncryptRaw", key, nonce, plain, aad, tag);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static byte[] Seal(byte[] key, byte[] plain, string aad)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "Seal", key, plain, aad);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static byte[] Open(byte[] key, byte[] blob, string aad)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "Open", key, blob, aad);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static byte[] Magic { get { return Mod.Get<byte[]>(Modules.Locked, "VaultCrypto", "Magic", default(byte[])); } }
    public static byte[] ChunkAad(string folderId, string fileId, uint i, bool last)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "ChunkAad", folderId, fileId, i, last);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static byte[] ChunkNonce(byte[] prefix, uint i)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "ChunkNonce", prefix, i);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static int ReadFull(Stream s, byte[] b, int want)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "ReadFull", s, b, want);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static void EncryptStream(byte[] key, string folderId, string fileId, Stream src, Stream dst, out string sha, out long size)
    {
        object[] __a = new object[] { key, folderId, fileId, src, dst, null, 0 };
        object __r = Mod.CallOut(Modules.Locked, "VaultCrypto", "EncryptStream", __a, null);
        sha = __a[5] == null ? default(string) : (string)__a[5];
        size = __a[6] == null ? default(long) : (long)__a[6];
    }
    public static string DecryptStream(byte[] key, string folderId, string fileId, Stream src, Stream dst)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "DecryptStream", key, folderId, fileId, src, dst);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string HashFile(string path)
    {
        object __r = Mod.Call(Modules.Locked, "VaultCrypto", "HashFile", path);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

static class VaultHello
{
    public static bool ForceUnavailable { get { return Mod.Get<bool>(Modules.Locked, "VaultHello", "ForceUnavailable", default(bool)); } set { Mod.Set(Modules.Locked, "VaultHello", "ForceUnavailable", value); } }
    public const string Ksp = "Microsoft Passport Key Storage Provider";
    public const int PadPkcs1 = 2, Silent = 0x40;
    public const int UserCancelled = unchecked((int)0x80090036);
    public static int checkedAt { get { return Mod.Get<int>(Modules.Locked, "VaultHello", "checkedAt", default(int)); } set { Mod.Set(Modules.Locked, "VaultHello", "checkedAt", value); } }
    public static bool lastOk { get { return Mod.Get<bool>(Modules.Locked, "VaultHello", "lastOk", default(bool)); } set { Mod.Set(Modules.Locked, "VaultHello", "lastOk", value); } }
    public static string KeyName()
    {
        object __r = Mod.Call(Modules.Locked, "VaultHello", "KeyName");
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool Available()
    {
        object __r = Mod.Call(Modules.Locked, "VaultHello", "Available");
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static IntPtr OpenKey(string name, bool silent)
    {
        object __r = Mod.Call(Modules.Locked, "VaultHello", "OpenKey", name, silent);
        if (__r == null) return default(IntPtr);
        return (IntPtr)__r;
    }
    public static byte[] Wrap(string keyName, byte[] secret)
    {
        object __r = Mod.Call(Modules.Locked, "VaultHello", "Wrap", keyName, secret);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static byte[] Unwrap(string keyName, byte[] wrapped, IntPtr hwnd, string message, out int status)
    {
        object[] __a = new object[] { keyName, wrapped, hwnd, message, 0 };
        object __r = Mod.CallOut(Modules.Locked, "VaultHello", "Unwrap", __a, null);
        status = __a[4] == null ? default(int) : (int)__a[4];
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
}

static class LockedVault
{
    public static string Root { get { return Mod.Get<string>(Modules.Locked, "LockedVault", "Root", default(string)); } set { Mod.Set(Modules.Locked, "LockedVault", "Root", value); } }
    public static string TempRoot { get { return Mod.Get<string>(Modules.Locked, "LockedVault", "TempRoot", default(string)); } set { Mod.Set(Modules.Locked, "LockedVault", "TempRoot", value); } }
    public const string Prefix = "dpvault:";
    public const string LockGlyph = "\uE72E";
    public static int IdleMinutes { get { return Mod.Get<int>(Modules.Locked, "LockedVault", "IdleMinutes", default(int)); } set { Mod.Set(Modules.Locked, "LockedVault", "IdleMinutes", value); } }
    public const int MinPassword = 6;
    public static int OpenGraceSeconds { get { return Mod.Get<int>(Modules.Locked, "LockedVault", "OpenGraceSeconds", default(int)); } set { Mod.Set(Modules.Locked, "LockedVault", "OpenGraceSeconds", value); } }
    public static JavaScriptSerializer js { get { return Mod.Get<JavaScriptSerializer>(Modules.Locked, "LockedVault", "js", default(JavaScriptSerializer)); } }
    public static UTF8Encoding U8 { get { return Mod.Get<UTF8Encoding>(Modules.Locked, "LockedVault", "U8", default(UTF8Encoding)); } }
    public static List<Opened> opened { get { return Mod.Get<List<Opened>>(Modules.Locked, "LockedVault", "opened", default(List<Opened>)); } }
    static Action<string> _AutoLock;
    public static event Action<string> AutoLock { add { _AutoLock += value; Mod.AddEvent(Modules.Locked, "LockedVault", "AutoLock", value); } remove { _AutoLock -= value; Mod.RemoveEvent(Modules.Locked, "LockedVault", "AutoLock", value); } }
    public static string Dir(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "Dir", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string HeaderPath(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "HeaderPath", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string IndexPath(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "IndexPath", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string FilesDir(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "FilesDir", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string BlobPath(string id, string entryId)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "BlobPath", id, entryId);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string AadPw(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "AadPw", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string AadIndex(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "AadIndex", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool IsVaultPath(string p) { return p != null && p.StartsWith(Prefix, StringComparison.Ordinal); }
    public static bool Exists(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "Exists", id);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool IsUnlocked(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "IsUnlocked", id);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool HasFiles(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "HasFiles", id);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static VaultHeader Header(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "Header", id);
        if (__r == null) return default(VaultHeader);
        return (VaultHeader)__r;
    }
    public static void WriteAtomic(string path, byte[] data)
    {
        Mod.Call(Modules.Locked, "LockedVault", "WriteAtomic", path, data);
    }
    public static void WriteHeader(string id, VaultHeader h)
    {
        Mod.Call(Modules.Locked, "LockedVault", "WriteHeader", id, h);
    }
    public static Session Get(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "Get", id);
        if (__r == null) return default(Session);
        return (Session)__r;
    }
    public static void Attach(FolderCfg c)
    {
        Mod.Call(Modules.Locked, "LockedVault", "Attach", c);
    }
    public static bool OwnsList(FolderCfg c)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "OwnsList", c);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void Create(string id, string password)
    {
        Mod.Call(Modules.Locked, "LockedVault", "Create", id, password);
    }
    public static byte[] KeyFromPassword(string id, string password)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "KeyFromPassword", id, password);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static bool CheckPassword(string id, string password)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "CheckPassword", id, password);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool Unlock(string id, string password)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "Unlock", id, password);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void Open(string id, byte[] key)
    {
        Mod.Call(Modules.Locked, "LockedVault", "Open", id, key);
    }
    public static AppCfg ToApp(VaultEntry e)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "ToApp", e);
        if (__r == null) return default(AppCfg);
        return (AppCfg)__r;
    }
    public static void Lock(string id)
    {
        Mod.Call(Modules.Locked, "LockedVault", "Lock", id);
    }
    public static void LockAll()
    {
        Mod.Call(Modules.Locked, "LockedVault", "LockAll");
    }
    public static void Touch(string id)
    {
        Mod.Call(Modules.Locked, "LockedVault", "Touch", id);
    }
    public static string HelloKeyFor(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "HelloKeyFor", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool HelloOn(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "HelloOn", id);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool HelloEnable(string id, string password, out string err)
    {
        object[] __a = new object[] { id, password, null };
        object __r = Mod.CallOut(Modules.Locked, "LockedVault", "HelloEnable", __a, null);
        err = __a[2] == null ? default(string) : (string)__a[2];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void HelloDisable(string id)
    {
        Mod.Call(Modules.Locked, "LockedVault", "HelloDisable", id);
    }
    public static bool UnlockWithHello(string id, IntPtr hwnd, string message, out string err)
    {
        object[] __a = new object[] { id, hwnd, message, null };
        object __r = Mod.CallOut(Modules.Locked, "LockedVault", "UnlockWithHello", __a, null);
        err = __a[3] == null ? default(string) : (string)__a[3];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool ChangePassword(string id, string oldPw, string newPw)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "ChangePassword", id, oldPw, newPw);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void SaveIndex(Session s)
    {
        Mod.Call(Modules.Locked, "LockedVault", "SaveIndex", s);
    }
    public static void SaveIfOwned(FolderCfg c)
    {
        Mod.Call(Modules.Locked, "LockedVault", "SaveIfOwned", c);
    }
    public static VaultEntry EntryOf(string id, AppCfg a)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "EntryOf", id, a);
        if (__r == null) return default(VaultEntry);
        return (VaultEntry)__r;
    }
    public static bool KeepInPlace(string p)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "KeepInPlace", p);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool SyncForTest { get { return Mod.Get<bool>(Modules.Locked, "LockedVault", "SyncForTest", default(bool)); } set { Mod.Set(Modules.Locked, "LockedVault", "SyncForTest", value); } }
    public static List<AppCfg> AddPaths(FolderCfg f, IEnumerable<string> paths, out int skipped, out int kept)
    {
        object[] __a = new object[] { f, paths, 0, 0 };
        object __r = Mod.CallOut(Modules.Locked, "LockedVault", "AddPaths", __a, null);
        skipped = __a[2] == null ? default(int) : (int)__a[2];
        kept = __a[3] == null ? default(int) : (int)__a[3];
        if (__r == null) return default(List<AppCfg>);
        return (List<AppCfg>)__r;
    }
    public static AppCfg AddOne(Session s, string p, string name, string icon, out int kept)
    {
        object[] __a = new object[] { s, p, name, icon, 0 };
        object __r = Mod.CallOut(Modules.Locked, "LockedVault", "AddOne", __a, null);
        kept = __a[4] == null ? default(int) : (int)__a[4];
        if (__r == null) return default(AppCfg);
        return (AppCfg)__r;
    }
    public static List<VaultPrep> Prepare(string folderId, IList<string> paths, Action<int, int> progress)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "Prepare", folderId, paths, progress);
        if (__r == null) return default(List<VaultPrep>);
        return (List<VaultPrep>)__r;
    }
    public static List<AppCfg> Commit(FolderCfg f, List<VaultPrep> preps, out int skipped)
    {
        object[] __a = new object[] { f, preps, 0 };
        object __r = Mod.CallOut(Modules.Locked, "LockedVault", "Commit", __a, null);
        skipped = __a[2] == null ? default(int) : (int)__a[2];
        if (__r == null) return default(List<AppCfg>);
        return (List<AppCfg>)__r;
    }
    public static bool Adopt(FolderCfg f, AppCfg it)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "Adopt", f, it);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string IconPng(string p)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "IconPng", p);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static BitmapSource IconFor(AppCfg a)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "IconFor", a);
        if (__r == null) return default(BitmapSource);
        return (BitmapSource)__r;
    }
    public static List<Session> AllSessions()
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "AllSessions");
        if (__r == null) return default(List<Session>);
        return (List<Session>)__r;
    }
    public static string Materialize(string id, AppCfg a)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "Materialize", id, a);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool InUse(string p)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "InUse", p);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static byte[] KeyOf(string id)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "KeyOf", id);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static void Reseal(string id, byte[] key, string entryId, string path, out string sha)
    {
        object[] __a = new object[] { id, key, entryId, path, null };
        object __r = Mod.CallOut(Modules.Locked, "LockedVault", "Reseal", __a, null);
        sha = __a[4] == null ? default(string) : (string)__a[4];
    }
    public static int Sweep(bool final)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "Sweep", final);
        if (__r == null) return default(int);
        return (int)__r;
    }
    public static void SyncLeftovers(Session s)
    {
        Mod.Call(Modules.Locked, "LockedVault", "SyncLeftovers", s);
    }
    public static string Extract(string id, AppCfg a, string destDir)
    {
        object __r = Mod.Call(Modules.Locked, "LockedVault", "Extract", id, a, destDir);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void DeleteItem(string id, AppCfg a)
    {
        Mod.Call(Modules.Locked, "LockedVault", "DeleteItem", id, a);
    }
    public static List<AppCfg> Unvault(string id, string password, string destDir, out List<string> failed)
    {
        object[] __a = new object[] { id, password, destDir, null };
        object __r = Mod.CallOut(Modules.Locked, "LockedVault", "Unvault", __a, null);
        failed = __a[3] == null ? default(List<string>) : (List<string>)__a[3];
        if (__r == null) return default(List<AppCfg>);
        return (List<AppCfg>)__r;
    }
    public static void DeleteVault(string id)
    {
        Mod.Call(Modules.Locked, "LockedVault", "DeleteVault", id);
    }
    public static DispatcherTimer timer { get { return Mod.Get<DispatcherTimer>(Modules.Locked, "LockedVault", "timer", default(DispatcherTimer)); } set { Mod.Set(Modules.Locked, "LockedVault", "timer", value); } }
    public static void Install(Dispatcher d)
    {
        Mod.Call(Modules.Locked, "LockedVault", "Install", d);
    }
    public static void Shutdown()
    {
        Mod.Call(Modules.Locked, "LockedVault", "Shutdown");
    }
}

static class LowPrio
{
    public static bool Begin()
    {
        object __r = Mod.Call(Modules.Locked, "LowPrio", "Begin");
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void End()
    {
        Mod.Call(Modules.Locked, "LowPrio", "End");
    }
}

static class CwI18n
{
    public static Regex PhRx { get { return Mod.Get<Regex>(Modules.Community, "CwI18n", "PhRx", default(Regex)); } }
    public static string Pick(Dictionary<string, string> m, string plain)
    {
        object __r = Mod.Call(Modules.Community, "CwI18n", "Pick", m, plain);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

static class CwPackageParser
{
    public static Regex VerRx { get { return Mod.Get<Regex>(Modules.Community, "CwPackageParser", "VerRx", default(Regex)); } }
    public static JavaScriptSerializer Js(int max)
    {
        object __r = Mod.Call(Modules.Community, "CwPackageParser", "Js", max);
        if (__r == null) return default(JavaScriptSerializer);
        return (JavaScriptSerializer)__r;
    }
    public static string Str(Dictionary<string, object> o, string k)
    {
        object __r = Mod.Call(Modules.Community, "CwPackageParser", "Str", o, k);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool HostOk(string h)
    {
        object __r = Mod.Call(Modules.Community, "CwPackageParser", "HostOk", h);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static CwPackage Parse(string json, out List<string> err)
    {
        object[] __a = new object[] { json, null };
        object __r = Mod.CallOut(Modules.Community, "CwPackageParser", "Parse", __a, null);
        err = __a[1] == null ? default(List<string>) : (List<string>)__a[1];
        if (__r == null) return default(CwPackage);
        return (CwPackage)__r;
    }
}

static class CwTemplate
{
    public static Regex Ph { get { return Mod.Get<Regex>(Modules.Community, "CwTemplate", "Ph", default(Regex)); } }
    public static object Get(object scope, string path)
    {
        object __r = Mod.Call(Modules.Community, "CwTemplate", "Get", scope, path);
        if (__r == null) return default(object);
        return (object)__r;
    }
    public static double Num(object v)
    {
        object __r = Mod.Call(Modules.Community, "CwTemplate", "Num", v);
        if (__r == null) return default(double);
        return (double)__r;
    }
    public static string Show(object v, string fmt)
    {
        object __r = Mod.Call(Modules.Community, "CwTemplate", "Show", v, fmt);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Fill(string t, object scope, object root)
    {
        object __r = Mod.Call(Modules.Community, "CwTemplate", "Fill", t, scope, root);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static object Value(string t, object scope, object root)
    {
        object __r = Mod.Call(Modules.Community, "CwTemplate", "Value", t, scope, root);
        if (__r == null) return default(object);
        return (object)__r;
    }
}

static class CwNet
{
    public static bool Allowed(string url, IList<string> hosts, out Uri u, out string why)
    {
        object[] __a = new object[] { url, hosts, null, null };
        object __r = Mod.CallOut(Modules.Community, "CwNet", "Allowed", __a, null);
        u = __a[2] == null ? default(Uri) : (Uri)__a[2];
        why = __a[3] == null ? default(string) : (string)__a[3];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool IsPublic(IPAddress a)
    {
        object __r = Mod.Call(Modules.Community, "CwNet", "IsPublic", a);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static byte[] Https(Uri u, int max, bool checkPublic)
    {
        object __r = Mod.Call(Modules.Community, "CwNet", "Https", u, max, checkPublic);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static byte[] HttpsBody(HttpWebRequest req, int max)
    {
        object __r = Mod.Call(Modules.Community, "CwNet", "HttpsBody", req, max);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static object GetJson(string url, IList<string> hosts)
    {
        object __r = Mod.Call(Modules.Community, "CwNet", "GetJson", url, hosts);
        if (__r == null) return default(object);
        return (object)__r;
    }
    public static byte[] GetImage(string url, IList<string> hosts)
    {
        object __r = Mod.Call(Modules.Community, "CwNet", "GetImage", url, hosts);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
}

static class CwCatalog
{
    public const string DefaultUrl = "https://raw.githubusercontent.com/MatanBoo/DeskPods-Widgets/main/index.json";
    public static Regex RelRx { get { return Mod.Get<Regex>(Modules.Community, "CwCatalog", "RelRx", default(Regex)); } }
    public static bool IsLocal(string url)
    {
        object __r = Mod.Call(Modules.Community, "CwCatalog", "IsLocal", url);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string LocalPath(string url)
    {
        object __r = Mod.Call(Modules.Community, "CwCatalog", "LocalPath", url);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static byte[] Read(string loc, int max)
    {
        object __r = Mod.Call(Modules.Community, "CwCatalog", "Read", loc, max);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static string Resolve(string catalog, string rel)
    {
        object __r = Mod.Call(Modules.Community, "CwCatalog", "Resolve", catalog, rel);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Sha(byte[] b)
    {
        object __r = Mod.Call(Modules.Community, "CwCatalog", "Sha", b);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<CwEntry> Parse(string json, out string err)
    {
        object[] __a = new object[] { json, null };
        object __r = Mod.CallOut(Modules.Community, "CwCatalog", "Parse", __a, null);
        err = __a[1] == null ? default(string) : (string)__a[1];
        if (__r == null) return default(List<CwEntry>);
        return (List<CwEntry>)__r;
    }
    public static List<CwEntry> Load(string url, out string err)
    {
        object[] __a = new object[] { url, null };
        object __r = Mod.CallOut(Modules.Community, "CwCatalog", "Load", __a, null);
        err = __a[1] == null ? default(string) : (string)__a[1];
        if (__r == null) return default(List<CwEntry>);
        return (List<CwEntry>)__r;
    }
}

static class CommunityStore
{
    public static string DirOverride { get { return Mod.Get<string>(Modules.Community, "CommunityStore", "DirOverride", default(string)); } set { Mod.Set(Modules.Community, "CommunityStore", "DirOverride", value); } }
    public static string Dir { get { return Mod.Get<string>(Modules.Community, "CommunityStore", "Dir", default(string)); } }
    public static string FileOf(string id)
    {
        object __r = Mod.Call(Modules.Community, "CommunityStore", "FileOf", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool Installed(string id)
    {
        object __r = Mod.Call(Modules.Community, "CommunityStore", "Installed", id);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static CwPackage Load(string id)
    {
        object __r = Mod.Call(Modules.Community, "CommunityStore", "Load", id);
        if (__r == null) return default(CwPackage);
        return (CwPackage)__r;
    }
    public static bool Install(CwEntry e, out string err)
    {
        object[] __a = new object[] { e, null };
        object __r = Mod.CallOut(Modules.Community, "CommunityStore", "Install", __a, null);
        err = __a[1] == null ? default(string) : (string)__a[1];
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool IsNewer(CwEntry e, CwPackage installed)
    {
        object __r = Mod.Call(Modules.Community, "CommunityStore", "IsNewer", e, installed);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static List<string> UpdateFrom(IEnumerable<CwEntry> catalog)
    {
        object __r = Mod.Call(Modules.Community, "CommunityStore", "UpdateFrom", catalog);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
    public static void WriteFile(string f, byte[] b)
    {
        Mod.Call(Modules.Community, "CommunityStore", "WriteFile", f, b);
    }
    public static DateTime Stamp(string id)
    {
        object __r = Mod.Call(Modules.Community, "CommunityStore", "Stamp", id);
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static string[] Source(string id)
    {
        object __r = Mod.Call(Modules.Community, "CommunityStore", "Source", id);
        if (__r == null) return default(string[]);
        return (string[])__r;
    }
    public static void RememberSha(string id, string sha)
    {
        Mod.Call(Modules.Community, "CommunityStore", "RememberSha", id, sha);
    }
    public static void BaselineHashes()
    {
        Mod.Call(Modules.Community, "CommunityStore", "BaselineHashes");
    }
    public static string RecordedSha(string id)
    {
        object __r = Mod.Call(Modules.Community, "CommunityStore", "RecordedSha", id);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Remove(string id)
    {
        Mod.Call(Modules.Community, "CommunityStore", "Remove", id);
    }
}

static class CwRender
{
    public static FrameworkElement Build(CwPackage p, Dictionary<string, object> data, Func<string, double, bool, double, TextBlock> T, Func<double, Brush> Fg, Color accent, Dictionary<string, BitmapSource> images, List<Action> tickers)
    {
        object __r = Mod.Call(Modules.Community, "CwRender", "Build", p, data, T, Fg, accent, images, tickers);
        if (__r == null) return default(FrameworkElement);
        return (FrameworkElement)__r;
    }
    public static TextBlock Wrap(TextBlock t, double bottom)
    {
        object __r = Mod.Call(Modules.Community, "CwRender", "Wrap", t, bottom);
        if (__r == null) return default(TextBlock);
        return (TextBlock)__r;
    }
}

class CommunityWidget
{
    internal object Inner;
    public CommunityWidget() { }
    internal CommunityWidget(object inner) { Inner = inner; }
    public void Fetch(CwSource s)
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Fetch", s);
    }
    public void Stop()
    {
        if (Inner == null) return;
        Mod.CallInstance(Inner, "Stop");
    }
}

static class StoreMedia
{
    public const int MaxImage = 2 * 1048576, MaxCache = 50 * 1048576, MaxMedia = 8;
    public static string[] GitHubHosts { get { return Mod.Get<string[]>(Modules.Community, "StoreMedia", "GitHubHosts", default(string[])); } }
    public static Regex UserRx { get { return Mod.Get<Regex>(Modules.Community, "StoreMedia", "UserRx", default(Regex)); } }
    public static Regex RelRx { get { return Mod.Get<Regex>(Modules.Community, "StoreMedia", "RelRx", default(Regex)); } }
    public static string DirOverride { get { return Mod.Get<string>(Modules.Community, "StoreMedia", "DirOverride", default(string)); } set { Mod.Set(Modules.Community, "StoreMedia", "DirOverride", value); } }
    public static string Dir { get { return Mod.Get<string>(Modules.Community, "StoreMedia", "Dir", default(string)); } }
    public static string Avatar(string user)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "Avatar", user);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Profile(string user)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "Profile", user);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool UserOk(string u)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "UserOk", u);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool IsVideo(string url)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "IsVideo", url);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool RefOk(string s, bool video)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "RefOk", s, video);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool HostOk(Uri u, string catalogHost)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "HostOk", u, catalogHost);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static string Resolve(string packageLoc, string rel)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "Resolve", packageLoc, rel);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool LooksLikeImage(byte[] b)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "LooksLikeImage", b);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static byte[] Download(Uri u, string catalogHost, int max)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "Download", u, catalogHost, max);
        if (__r == null) return default(byte[]);
        return (byte[])__r;
    }
    public static string Key(string loc)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "Key", loc);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static string Image(string loc, string catalogHost)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "Image", loc, catalogHost);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static void Forget(string loc)
    {
        Mod.Call(Modules.Community, "StoreMedia", "Forget", loc);
    }
    public static void ForgetPackage(string packageLoc, CwPackage p)
    {
        Mod.Call(Modules.Community, "StoreMedia", "ForgetPackage", packageLoc, p);
    }
    public static void Prune()
    {
        Mod.Call(Modules.Community, "StoreMedia", "Prune");
    }
    public static bool CanOpen(string loc, string catalogHost)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "CanOpen", loc, catalogHost);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void Open(string loc, string catalogHost)
    {
        Mod.Call(Modules.Community, "StoreMedia", "Open", loc, catalogHost);
    }
    public static BitmapSource Load(string file, int width)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "Load", file, width);
        if (__r == null) return default(BitmapSource);
        return (BitmapSource)__r;
    }
    public static string CatalogHost(string catalogUrl)
    {
        object __r = Mod.Call(Modules.Community, "StoreMedia", "CatalogHost", catalogUrl);
        if (__r == null) return default(string);
        return (string)__r;
    }
}

static class OfficialInfo
{
    public const string Author = "MatanBoo";
    public static DateTime Published(string kind)
    {
        object __r = Mod.Call(Modules.Community, "OfficialInfo", "Published", kind);
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static DateTime Updated(string kind)
    {
        object __r = Mod.Call(Modules.Community, "OfficialInfo", "Updated", kind);
        if (__r == null) return default(DateTime);
        return (DateTime)__r;
    }
    public static string Version { get { return Mod.Get<string>(Modules.Community, "OfficialInfo", "Version", default(string)); } }
    public static string ShotDirOverride { get { return Mod.Get<string>(Modules.Community, "OfficialInfo", "ShotDirOverride", default(string)); } set { Mod.Set(Modules.Community, "OfficialInfo", "ShotDirOverride", value); } }
    public static List<string> Shots(string kind)
    {
        object __r = Mod.Call(Modules.Community, "OfficialInfo", "Shots", kind);
        if (__r == null) return default(List<string>);
        return (List<string>)__r;
    }
}

static class StoreTest
{
    public static int Cli(string[] a)
    {
        object __r = Mod.Call(Modules.Community, "StoreTest", "Cli", a);
        if (__r == null) return default(int);
        return (int)__r;
    }
}

static class RecycleBin
{
    public const string Clsid = "{645FF040-5081-101B-9F08-00AA002F954E}";
    public const string Parse = "::" + Clsid;
    public static long Count()
    {
        object __r = Mod.Call(Modules.Recycle, "RecycleBin", "Count");
        if (__r == null) return default(long);
        return (long)__r;
    }
    public static string Label(long count, Func<string, string> tr)
    {
        object __r = Mod.Call(Modules.Recycle, "RecycleBin", "Label", count, tr);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static bool IsShortcut(string path)
    {
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return false;
        string n = Regex.Replace(Path.GetFileNameWithoutExtension(path), @"\s*\(\d+\)$", "").Trim();
        return L.All("סל מיחזור").Concat(new[] { "Recycle Bin" }).Any(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase));
    }
    public static Func<bool> InFolderOverride { get { return Mod.Get<Func<bool>>(Modules.Recycle, "RecycleBin", "InFolderOverride", default(Func<bool>)); } set { Mod.Set(Modules.Recycle, "RecycleBin", "InFolderOverride", value); } }
    public static DateTime inAt { get { return Mod.Get<DateTime>(Modules.Recycle, "RecycleBin", "inAt", default(DateTime)); } set { Mod.Set(Modules.Recycle, "RecycleBin", "inAt", value); } }
    public static bool inVal { get { return Mod.Get<bool>(Modules.Recycle, "RecycleBin", "inVal", default(bool)); } set { Mod.Set(Modules.Recycle, "RecycleBin", "inVal", value); } }
    public static bool OnDesktop(bool inFolder)
    {
        object __r = Mod.Call(Modules.Recycle, "RecycleBin", "OnDesktop", inFolder);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static bool InAnyFolder()
    {
        object __r = Mod.Call(Modules.Recycle, "RecycleBin", "InAnyFolder");
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void Invalidate()
    {
        Mod.Call(Modules.Recycle, "RecycleBin", "Invalidate");
    }
    public static bool AddToFolder(FolderCfg f, bool sync = true)
    {
        object __r = Mod.Call(Modules.Recycle, "RecycleBin", "AddToFolder", f, sync);
        if (__r == null) return default(bool);
        return (bool)__r;
    }
    public static void Open()
    {
        Mod.Call(Modules.Recycle, "RecycleBin", "Open");
    }
}

static class GameMode
{
    public static HostApp host { get { return Mod.Get<HostApp>(Modules.GameMode, "GameMode", "host", default(HostApp)); } set { Mod.Set(Modules.GameMode, "GameMode", "host", value); } }
    public static GameModeState state { get { return Mod.Get<GameModeState>(Modules.GameMode, "GameMode", "state", default(GameModeState)); } }
    public static DispatcherTimer poll { get { return Mod.Get<DispatcherTimer>(Modules.GameMode, "GameMode", "poll", default(DispatcherTimer)); } set { Mod.Set(Modules.GameMode, "GameMode", "poll", value); } }
    public static bool busy { get { return Mod.Get<bool>(Modules.GameMode, "GameMode", "busy", default(bool)); } set { Mod.Set(Modules.GameMode, "GameMode", "busy", value); } }
    public static bool Active { get { return Mod.Get<bool>(Modules.GameMode, "GameMode", "Active", default(bool)); } }
    public static bool ForceLite { get { return Mod.Get<bool>(Modules.GameMode, "GameMode", "ForceLite", default(bool)); } set { Mod.Set(Modules.GameMode, "GameMode", "ForceLite", value); } }
    public static bool Lite { get { return Mod.Get<bool>(Modules.GameMode, "GameMode", "Lite", default(bool)); } }
    public static string Game { get { return Mod.Get<string>(Modules.GameMode, "GameMode", "Game", default(string)); } }
    public static bool Enabled { get { return Mod.Get<bool>(Modules.GameMode, "GameMode", "Enabled", default(bool)); } }
    public static string PathOf(uint pid)
    {
        object __r = Mod.Call(Modules.GameMode, "GameMode", "PathOf", pid);
        if (__r == null) return default(string);
        return (string)__r;
    }
    public static List<GameInfo> Games()
    {
        object __r = Mod.Call(Modules.GameMode, "GameMode", "Games");
        if (__r == null) return default(List<GameInfo>);
        return (List<GameInfo>)__r;
    }
    public static void Attach(HostApp h)
    {
        Mod.Call(Modules.GameMode, "GameMode", "Attach", h);
    }
    public static void OnForeground(IntPtr hwnd)
    {
        Mod.Call(Modules.GameMode, "GameMode", "OnForeground", hwnd);
    }
    public static void NoteLaunch(GameInfo g)
    {
        Mod.Call(Modules.GameMode, "GameMode", "NoteLaunch", g);
    }
    public static void SettingChanged()
    {
        Mod.Call(Modules.GameMode, "GameMode", "SettingChanged");
    }
    public static void Check()
    {
        Mod.Call(Modules.GameMode, "GameMode", "Check");
    }
    public static void Apply(int t)
    {
        Mod.Call(Modules.GameMode, "GameMode", "Apply", t);
    }
    public static void Quiet()
    {
        Mod.Call(Modules.GameMode, "GameMode", "Quiet");
    }
    public static void Wake()
    {
        Mod.Call(Modules.GameMode, "GameMode", "Wake");
    }
}
