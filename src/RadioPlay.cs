using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Media;
using System.Windows.Threading;

// Radio playback for Windows 10/11 with no external libraries.
// WPF MediaPlayer talks to the old Windows Media Player network stack, which fails on modern TLS and on
// HTTP/1.0 Icecast / Shoutcast / StreamTheWorld responses (Kan 88 and most of Radio Browser). This player:
//   1. resolves .m3u / .pls (and follows a few hops) on a background thread,
//   2. pulls the real stream with HttpWebRequest (TLS 1.2+, redirects, ICY metadata stripped),
//   3. re-serves it as ordinary HTTP/1.1 on 127.0.0.1 with a random per-session path,
//   4. plays that local URL (or an HLS .m3u8, which Media Foundation handles itself) through IMFMediaEngine.
// HLS segments that are AAC/MP3 or MPEG-TS audio are stitched into the same relay. fMP4 / LATM fall through
// to Media Foundation's own HLS source. If the engine cannot be created, a local progressive stream falls
// back to MediaPlayer. Volume is 0..100. Stop / switch / dispose closes the socket, the request and the COM engine.

static class RadioLists
{
    public static string PathOf(string url)
    {
        Uri u; if (!Uri.TryCreate(url ?? "", UriKind.Absolute, out u)) return "";
        return (u.AbsolutePath ?? "").ToLowerInvariant();
    }
    public static string UrlKind(string url)
    {
        if (!RadioDir.OkUrl(url)) return "bad";
        string p = PathOf(url);
        if (p.EndsWith(".m3u8")) return "hls";
        if (p.EndsWith(".m3u") || p.EndsWith(".pls")) return "list";
        return "stream";
    }
    public static bool IsHls(string body) { return !string.IsNullOrEmpty(body) && body.IndexOf("#EXT-X-", StringComparison.OrdinalIgnoreCase) >= 0; }
    public static bool IsMaster(string body) { return !string.IsNullOrEmpty(body) && body.IndexOf("#EXT-X-STREAM-INF", StringComparison.OrdinalIgnoreCase) >= 0; }
    public static bool LooksLikePlaylist(byte[] b, int n)
    {
        if (b == null || n <= 0) return false;
        int i = 0;
        while (i < n && (b[i] == ' ' || b[i] == '\t' || b[i] == '\r' || b[i] == '\n' || b[i] == 0xEF || b[i] == 0xBB || b[i] == 0xBF)) i++;
        if (i >= n) return false;
        string s = Encoding.ASCII.GetString(b, i, Math.Min(n - i, 80));
        if (s.StartsWith("#EXTM3U", StringComparison.OrdinalIgnoreCase)) return true;
        if (s.StartsWith("[playlist]", StringComparison.OrdinalIgnoreCase)) return true;
        if (s.StartsWith("File1=", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
    public static string Abs(string baseUrl, string rel)
    {
        if (string.IsNullOrEmpty(rel)) return null;
        rel = rel.Trim().Trim('"');
        if (rel.Length == 0) return null;
        if (RadioDir.OkUrl(rel)) return rel;
        Uri b, u;
        if (!Uri.TryCreate(baseUrl ?? "", UriKind.Absolute, out b)) return null;
        if (!Uri.TryCreate(b, rel, out u)) return null;
        if (u.Scheme != "http" && u.Scheme != "https") return null;
        return u.AbsoluteUri;
    }
    public static List<string> Urls(string body, string baseUrl)
    {
        var r = new List<string>();
        if (string.IsNullOrEmpty(body)) return r;
        string norm = body.Replace("\r", "");
        bool ext = norm.IndexOf("#EXT", StringComparison.OrdinalIgnoreCase) >= 0;
        bool pls = !ext && (norm.IndexOf("[playlist]", StringComparison.OrdinalIgnoreCase) >= 0 || norm.IndexOf("File1=", StringComparison.OrdinalIgnoreCase) >= 0);
        foreach (var raw in norm.Split('\n'))
        {
            string t = raw.Trim();
            if (t.Length == 0) continue;
            if (pls)
            {
                int eq = t.IndexOf('='); if (eq <= 4) continue;
                string key = t.Substring(0, eq).Trim();
                if (key.Length < 5 || !key.StartsWith("File", StringComparison.OrdinalIgnoreCase)) continue;
                int num; if (!int.TryParse(key.Substring(4), out num)) continue;
                string abs = Abs(baseUrl, t.Substring(eq + 1));
                if (abs != null) r.Add(abs);
                continue;
            }
            if (t.StartsWith("#")) continue;
            string one = Abs(baseUrl, t);
            if (one != null) r.Add(one);
        }
        return r;
    }
    public static string FirstStream(string body, string baseUrl) { var u = Urls(body, baseUrl); return u.Count > 0 ? u[0] : null; }
    public static List<RadioVar> Variants(string body, string baseUrl)
    {
        var r = new List<RadioVar>();
        if (string.IsNullOrEmpty(body)) return r;
        bool pend = false; int bw = 0; string codecs = "";
        foreach (var raw in body.Replace("\r", "").Split('\n'))
        {
            string t = raw.Trim(); if (t.Length == 0) continue;
            if (t.StartsWith("#EXT-X-STREAM-INF", StringComparison.OrdinalIgnoreCase)) { pend = true; bw = AttrInt(t, "BANDWIDTH"); codecs = AttrStr(t, "CODECS"); continue; }
            if (t.StartsWith("#")) continue;
            if (!pend) continue;
            pend = false;
            string abs = Abs(baseUrl, t); if (abs == null) continue;
            r.Add(new RadioVar { Url = abs, Bandwidth = bw, Codecs = codecs });
        }
        return r;
    }
    public static string PickVariant(string body, string baseUrl)
    {
        var vars = Variants(body, baseUrl); if (vars.Count == 0) return null;
        RadioVar best = null;
        foreach (var v in vars)
        {
            if (best == null) { best = v; continue; }
            bool av = IsVideo(v.Codecs), bv = IsVideo(best.Codecs);
            if (av != bv) { if (!av) best = v; continue; }
            if (v.Bandwidth > 0 && (best.Bandwidth == 0 || v.Bandwidth < best.Bandwidth)) best = v;
        }
        return best == null ? null : best.Url;
    }
    public static List<RadioSeg> Segments(string body, string baseUrl, out int target, out bool end)
    {
        var r = new List<RadioSeg>(); target = 6; end = false; int seq = 0;
        if (string.IsNullOrEmpty(body)) return r;
        double dur = 0; bool have = false;
        foreach (var raw in body.Replace("\r", "").Split('\n'))
        {
            string t = raw.Trim(); if (t.Length == 0) continue;
            if (t.StartsWith("#EXT-X-MEDIA-SEQUENCE", StringComparison.OrdinalIgnoreCase)) { int c = t.IndexOf(':'); int n; if (c >= 0 && int.TryParse(t.Substring(c + 1).Trim(), out n)) seq = n; continue; }
            if (t.StartsWith("#EXT-X-TARGETDURATION", StringComparison.OrdinalIgnoreCase)) { int c = t.IndexOf(':'); int n; if (c >= 0 && int.TryParse(t.Substring(c + 1).Trim(), out n) && n > 0) target = n; continue; }
            if (t.StartsWith("#EXT-X-ENDLIST", StringComparison.OrdinalIgnoreCase)) { end = true; continue; }
            if (t.StartsWith("#EXTINF", StringComparison.OrdinalIgnoreCase))
            {
                int c = t.IndexOf(':'); int comma = t.IndexOf(',');
                string num = c >= 0 ? t.Substring(c + 1, (comma > c ? comma : t.Length) - (c + 1)).Trim() : "";
                double dv; if (double.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out dv)) { dur = dv; have = true; }
                continue;
            }
            if (t.StartsWith("#")) continue;
            string abs = Abs(baseUrl, t); if (abs == null) continue;
            r.Add(new RadioSeg { Url = abs, Dur = have ? dur : target, Seq = seq });
            seq++; have = false;
        }
        return r;
    }
    // Follow .m3u / .pls a few times. .m3u8, or a playlist body that is HLS, is returned as kind "hls" (play that URL).
    public static string Resolve(string url, Func<string, string> fetch, out string kind)
    {
        kind = "none";
        var seen = new List<string>();
        for (int d = 0; d < 4; d++)
        {
            if (!RadioDir.OkUrl(url) || seen.Contains(url)) return null;
            seen.Add(url);
            string uk = UrlKind(url);
            if (uk == "stream") { kind = "stream"; return url; }
            if (uk == "hls") { kind = "hls"; return url; }
            if (uk != "list" || fetch == null) return null;
            string body; try { body = fetch(url); } catch { return null; }
            if (string.IsNullOrEmpty(body)) return null;
            if (IsHls(body)) { kind = "hls"; return url; }
            string next = FirstStream(body, url);
            if (next == null) return null;
            url = next;
        }
        return null;
    }
    static bool IsVideo(string codecs)
    {
        if (string.IsNullOrEmpty(codecs)) return false;
        string c = codecs.ToLowerInvariant();
        return c.IndexOf("avc") >= 0 || c.IndexOf("hev") >= 0 || c.IndexOf("hvc") >= 0 || c.IndexOf("vp9") >= 0 || c.IndexOf("vp8") >= 0 || c.IndexOf("av01") >= 0;
    }
    static string AttrStr(string line, string key)
    {
        int i = line.IndexOf(key + "=", StringComparison.OrdinalIgnoreCase); if (i < 0) return "";
        i += key.Length + 1; if (i >= line.Length) return "";
        if (line[i] == '"') { int j = line.IndexOf('"', i + 1); return j < 0 ? line.Substring(i + 1) : line.Substring(i + 1, j - i - 1); }
        int k = i; while (k < line.Length && line[k] != ',' && line[k] != ' ') k++;
        return line.Substring(i, k - i);
    }
    static int AttrInt(string line, string key) { int n; int.TryParse(AttrStr(line, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out n); return n; }
}
public class RadioVar { public string Url = "", Codecs = ""; public int Bandwidth; }
public class RadioSeg { public string Url = ""; public double Dur; public int Seq; }

static class RadioType
{
    public static string Ext(string ct, string url, byte[] b, int n)
    {
        string c = (ct ?? "").ToLowerInvariant();
        int semi = c.IndexOf(';'); if (semi >= 0) c = c.Substring(0, semi).Trim();
        if (c == "audio/flac" || c == "audio/x-flac") return ".flac";
        if (c == "audio/wav" || c == "audio/x-wav" || c == "audio/wave") return ".wav";
        if (c == "audio/x-ms-wma" || c == "audio/wma" || c == "video/x-ms-asf") return ".wma";
        if (c == "audio/opus") return ".opus";
        if (c == "audio/ogg" || c == "application/ogg") return ".ogg";
        if (c == "audio/aac" || c == "audio/aacp" || c == "audio/x-aac") return ".aac";
        if (c == "audio/mpeg" || c == "audio/mp3") return ".mp3";
        string magic = Magic(b, n);
        if (magic != null) return magic;
        string p = RadioLists.PathOf(url);
        if (p.EndsWith(".flac")) return ".flac";
        if (p.EndsWith(".wav")) return ".wav";
        if (p.EndsWith(".wma")) return ".wma";
        if (p.EndsWith(".opus")) return ".opus";
        if (p.EndsWith(".ogg")) return ".ogg";
        if (p.EndsWith(".aac")) return ".aac";
        return ".mp3";
    }
    public static string Magic(byte[] b, int n)
    {
        if (b == null || n < 2) return null;
        if (n >= 3 && b[0] == 'I' && b[1] == 'D' && b[2] == '3') return ".mp3";
        if (n >= 4 && b[0] == 'f' && b[1] == 'L' && b[2] == 'a' && b[3] == 'C') return ".flac";
        if (n >= 4 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F') return ".wav";
        if (n >= 4 && b[0] == 'O' && b[1] == 'g' && b[2] == 'g' && b[3] == 'S') return ".ogg";
        if (n >= 4 && b[0] == 0x30 && b[1] == 0x26 && b[2] == 0xB2 && b[3] == 0x75) return ".wma";
        if (b[0] == 0xFF && (b[1] & 0xE0) == 0xE0) return ((b[1] >> 1) & 3) == 0 ? ".aac" : ".mp3";
        return null;
    }
    public static string Mime(string ext)
    {
        if (ext == ".aac") return "audio/aac";
        if (ext == ".flac") return "audio/flac";
        if (ext == ".wav") return "audio/wav";
        if (ext == ".wma") return "audio/x-ms-wma";
        if (ext == ".ogg") return "audio/ogg";
        if (ext == ".opus") return "audio/opus";
        return "audio/mpeg";
    }
    public static bool Fmp4(string url)
    {
        string p = RadioLists.PathOf(url);
        return p.EndsWith(".m4s") || p.EndsWith(".mp4") || p.EndsWith(".m4a") || p.EndsWith(".cmfv") || p.EndsWith(".cmfa");
    }
}

// Shoutcast inserts a length byte and N*16 metadata bytes every `interval` audio bytes. Strip them.
sealed class RadioIcy
{
    public int Interval, Pending, Meta;
    public RadioIcy(int interval) { Interval = interval > 0 && interval <= 65536 ? interval : 0; Pending = Interval; Meta = 0; }
    public int Strip(byte[] src, int n, byte[] dst)
    {
        if (src == null || n <= 0) return 0;
        if (n > src.Length) n = src.Length;
        if (Interval <= 0) { Buffer.BlockCopy(src, 0, dst, 0, n); return n; }
        int i = 0, w = 0;
        while (i < n)
        {
            if (Meta == -1)
            {
                Meta = src[i] * 16; i++;
                if (Meta == 0) { Pending = Interval; Meta = 0; }
                continue;
            }
            if (Meta > 0)
            {
                int k = Math.Min(Meta, n - i); i += k; Meta -= k;
                if (Meta == 0) Pending = Interval;
                continue;
            }
            int take = Math.Min(Pending, n - i);
            Buffer.BlockCopy(src, i, dst, w, take);
            i += take; w += take; Pending -= take;
            if (Pending == 0) Meta = -1;
        }
        return w;
    }
}

// MPEG-TS audio extractor for HLS segments (ADTS AAC and MPEG audio). LATM (stream type 0x11) is reported and left to Media Foundation.
sealed class RadioTs
{
    public int AudioPid = -1, StreamType, PmtPid = -1;
    MemoryStream pes;
    MemoryStream sink;
    public byte[] Push(byte[] data, int n)
    {
        if (data == null || n < 188 || data[0] != 0x47) return null;
        if (n > data.Length) n = data.Length;
        sink = new MemoryStream();
        int packets = n / 188;
        for (int p = 0; p < packets; p++)
        {
            int o = p * 188;
            if (data[o] != 0x47) continue;
            bool pusi = (data[o + 1] & 0x40) != 0;
            int pid = ((data[o + 1] & 0x1F) << 8) | data[o + 2];
            int adapt = (data[o + 3] >> 4) & 3;
            int pos = o + 4;
            if (adapt == 2 || adapt == 3)
            {
                if (pos >= o + 188) continue;
                int alen = data[pos];
                pos = pos + 1 + alen;
            }
            if (adapt != 1 && adapt != 3) continue;
            if (pos < o + 4 || pos >= o + 188) continue;
            int len = o + 188 - pos;
            if (pid == 0 || (PmtPid >= 0 && pid == PmtPid)) Psi(data, pos, len, pusi, pid);
            else if (AudioPid >= 0 && pid == AudioPid) Audio(data, pos, len, pusi);
        }
        Flush();
        var got = sink.ToArray(); sink = null;
        return got;
    }
    void Audio(byte[] data, int pos, int len, bool pusi)
    {
        if (pusi) { Flush(); pes = new MemoryStream(); }
        if (pes == null) return;
        pes.Write(data, pos, len);
    }
    void Flush()
    {
        if (pes == null) return;
        byte[] buf = pes.ToArray(); pes = null;
        if (sink == null || buf.Length < 9 || buf[0] != 0 || buf[1] != 0 || buf[2] != 1) return;
        int off = 9 + buf[8];
        if (off < 0 || off > buf.Length) return;
        if (off < buf.Length) sink.Write(buf, off, buf.Length - off);
    }
    void Psi(byte[] d, int pos, int len, bool pusi, int pid)
    {
        int p = pos, end = pos + len;
        if (pusi) { if (p >= end) return; p += 1 + d[p]; }
        if (p + 12 > end) return;
        int table = d[p];
        int sectionLen = ((d[p + 1] & 0x0F) << 8) | d[p + 2];
        int secEnd = Math.Min(end, p + 3 + sectionLen - 4);
        if (pid == 0 && table == 0)
        {
            for (int i = p + 8; i + 4 <= secEnd; i += 4)
            {
                int prog = (d[i] << 8) | d[i + 1];
                int epid = ((d[i + 2] & 0x1F) << 8) | d[i + 3];
                if (prog != 0) { PmtPid = epid; break; }
            }
        }
        else if (pid == PmtPid && table == 2)
        {
            int pil = ((d[p + 10] & 0x0F) << 8) | d[p + 11];
            int i = p + 12 + pil;
            while (i + 5 <= secEnd)
            {
                int st = d[i];
                int epid = ((d[i + 1] & 0x1F) << 8) | d[i + 2];
                int esl = ((d[i + 3] & 0x0F) << 8) | d[i + 4];
                if (IsAudio(st) && (AudioPid < 0 || (StreamType == 0x11 && st != 0x11))) { AudioPid = epid; StreamType = st; }
                i += 5 + esl;
            }
        }
    }
    static bool IsAudio(int st) { return st == 0x03 || st == 0x04 || st == 0x0F || st == 0x11; }
}

static class RadioHttp
{
    static int icyReady;
    public static void Tls()
    {
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
        try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)12288; } catch { }   // TLS 1.3 where the OS has it
        if (ServicePointManager.DefaultConnectionLimit < 8) ServicePointManager.DefaultConnectionLimit = 8;
    }
    public static void AllowIcy()
    {
        if (Interlocked.Exchange(ref icyReady, 1) == 1) return;
        try
        {
            // HttpWebRequest rejects "ICY 200 OK" (Shoutcast) unless this internal flag is on. TLS checks stay as they are.
            var t = typeof(System.Net.Configuration.SettingsSection).Assembly.GetType("System.Net.Configuration.SettingsSectionInternal");
            if (t == null) return;
            object s = t.InvokeMember("Section", BindingFlags.Static | BindingFlags.GetProperty | BindingFlags.NonPublic, null, null, new object[0]);
            FieldInfo f = t.GetField("useUnsafeHeaderParsing", BindingFlags.NonPublic | BindingFlags.Instance);
            if (s != null && f != null) f.SetValue(s, true);
        }
        catch { }
    }
    public static HttpWebRequest Make(string url, bool text)
    {
        Tls(); AllowIcy();
        var rq = (HttpWebRequest)WebRequest.Create(url);
        rq.Method = "GET";
        rq.UserAgent = WNet.UserAgent;
        rq.Accept = "*/*";
        rq.Timeout = text ? 10000 : 15000;
        rq.ReadWriteTimeout = text ? 10000 : 20000;
        rq.AllowAutoRedirect = true;
        rq.MaximumAutomaticRedirections = 8;
        rq.KeepAlive = false;
        rq.ProtocolVersion = HttpVersion.Version11;
        rq.AutomaticDecompression = text ? DecompressionMethods.GZip : DecompressionMethods.None;
        try { rq.AllowReadStreamBuffering = false; } catch { }
        try { rq.ServicePoint.Expect100Continue = false; } catch { }
        if (!text) rq.Headers["Icy-MetaData"] = "0";
        return rq;
    }
    public static string Text(string url, RadioSession owner)
    {
        var rq = Make(url, true);
        if (owner != null) owner.Inflight = rq;
        try
        {
            using (var resp = (HttpWebResponse)rq.GetResponse())
            using (var src = resp.GetResponseStream())
            {
                if (src == null) return "";
                var ms = new MemoryStream(); var buf = new byte[8192]; int n; long tot = 0;
                while ((n = src.Read(buf, 0, buf.Length)) > 0) { tot += n; if (tot > 1024 * 1024) break; ms.Write(buf, 0, n); if (owner != null && owner.Dead) break; }
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }
        finally { if (owner != null && owner.Inflight == rq) owner.Inflight = null; }
    }
    public static byte[] Bytes(string url, int max, RadioSession owner)
    {
        var rq = Make(url, false);
        if (owner != null) owner.Inflight = rq;
        try
        {
            using (var resp = (HttpWebResponse)rq.GetResponse())
            using (var src = resp.GetResponseStream())
            {
                if (src == null) return new byte[0];
                var ms = new MemoryStream(); var buf = new byte[16384]; int n;
                while ((n = src.Read(buf, 0, buf.Length)) > 0)
                {
                    if (owner != null && owner.Dead) break;
                    ms.Write(buf, 0, n);
                    if (ms.Length >= max) break;
                }
                return ms.ToArray();
            }
        }
        finally { if (owner != null && owner.Inflight == rq) owner.Inflight = null; }
    }
}

// Loopback HTTP server. Binds 127.0.0.1 only. The path is a 128-bit token so nothing else on the machine can pull the stream.
sealed class RadioRelay
{
    public static int Alive;
    public readonly string Url, Token;
    public readonly int Port;
    public volatile bool Listening;
    const int Cap = 1024 * 1024, Preroll = 65536;
    readonly byte[] ring = new byte[Cap];
    readonly object gate = new object();
    readonly ManualResetEvent data = new ManualResetEvent(false);
    readonly List<Thread> workers = new List<Thread>();
    readonly List<TcpClient> clients = new List<TcpClient>();
    readonly TcpListener listener;
    readonly Thread accept;
    readonly string expect, mime;
    long written;
    volatile bool stop, producerDone;
    int stopped;
    public static RadioRelay Open(string ext, string mime) { return new RadioRelay(ext, mime); }
    RadioRelay(string ext, string mimeType)
    {
        if (string.IsNullOrEmpty(ext) || ext[0] != '.') ext = ".mp3";
        mime = string.IsNullOrEmpty(mimeType) ? "audio/mpeg" : mimeType;
        var tok = new byte[16];
        using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(tok);
        var sb = new StringBuilder(32);
        for (int i = 0; i < tok.Length; i++) sb.Append(tok[i].ToString("x2"));
        Token = sb.ToString();
        expect = "/" + Token + "/live" + ext;
        listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start(8);
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Url = "http://127.0.0.1:" + Port.ToString(CultureInfo.InvariantCulture) + expect;
        Interlocked.Increment(ref Alive);
        Listening = true;
        accept = new Thread(AcceptLoop); accept.IsBackground = true; accept.Name = "radio-relay"; accept.Start();
    }
    public void Write(byte[] b, int n)
    {
        if (b == null || n <= 0 || stop) return;
        if (n > b.Length) n = b.Length;
        lock (gate)
        {
            int off = 0;
            while (off < n)
            {
                int pos = (int)(written % Cap);
                int chunk = Math.Min(n - off, Cap - pos);
                Buffer.BlockCopy(b, off, ring, pos, chunk);
                written += chunk; off += chunk;
            }
            data.Set();
        }
    }
    public void End() { producerDone = true; try { data.Set(); } catch { } }
    public void Stop()
    {
        if (Interlocked.Exchange(ref stopped, 1) == 1) return;
        stop = true; Listening = false;
        try { data.Set(); } catch { }
        try { listener.Stop(); } catch { }
        TcpClient[] cs; lock (clients) cs = clients.ToArray();
        foreach (var c in cs) { try { c.Close(); } catch { } }
        Thread[] ws; lock (workers) ws = workers.ToArray();
        foreach (var w in ws) { try { if (w != Thread.CurrentThread) w.Join(400); } catch { } }
        if (accept != null && accept != Thread.CurrentThread) { try { accept.Join(1200); } catch { } }
        try { data.Close(); } catch { }
        Interlocked.Decrement(ref Alive);
    }
    void AcceptLoop()
    {
        while (!stop)
        {
            TcpClient c = null;
            try { c = listener.AcceptTcpClient(); }
            catch { break; }
            if (stop || c == null) { if (c != null) try { c.Close(); } catch { } break; }
            var t = new Thread(ServeObj); t.IsBackground = true;
            lock (workers) workers.Add(t);
            t.Start(c);
        }
    }
    void ServeObj(object o)
    {
        var self = Thread.CurrentThread;
        try { Serve((TcpClient)o); }
        finally { lock (workers) workers.Remove(self); }
    }
    void Serve(TcpClient c)
    {
        try
        {
            var ep = c.Client.RemoteEndPoint as IPEndPoint;
            if (ep == null || !IPAddress.IsLoopback(ep.Address)) return;
            lock (clients) clients.Add(c);
            c.NoDelay = true;
            var ns = c.GetStream();
            ns.ReadTimeout = 4000; ns.WriteTimeout = 8000;
            string head = ReadHead(ns); if (head == null) return;
            string method, path;
            if (!Req(head, out method, out path)) { Status(ns, 400, "Bad Request"); return; }
            if (path != expect && path != expect + "/") { Status(ns, 404, "Not Found"); return; }
            if (method != "GET" && method != "HEAD") { Status(ns, 405, "Method Not Allowed"); return; }
            var ok = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: " + mime + "\r\nCache-Control: no-cache, no-store\r\nPragma: no-cache\r\nAccept-Ranges: none\r\nConnection: close\r\n\r\n");
            ns.Write(ok, 0, ok.Length);
            if (method == "HEAD") return;
            StreamTo(ns);
        }
        catch { }
        finally { lock (clients) clients.Remove(c); try { c.Close(); } catch { } }
    }
    void StreamTo(NetworkStream ns)
    {
        long pos; lock (gate) pos = written <= Cap ? 0 : Math.Max(0, written - Preroll);
        var scratch = new byte[16384];
        while (!stop)
        {
            int n = 0;
            lock (gate)
            {
                if (written > pos && written - pos > Cap) pos = Math.Max(0, written - Preroll);
                long avail = written - pos;
                if (avail > 0)
                {
                    int at = (int)(pos % Cap);
                    n = (int)Math.Min(avail, Math.Min(scratch.Length, Cap - at));
                    Buffer.BlockCopy(ring, at, scratch, 0, n);
                    pos += n;
                }
            }
            if (n > 0) ns.Write(scratch, 0, n);
            else
            {
                if (producerDone) { long w; lock (gate) w = written; if (pos >= w) break; }
                if (stop) break;
                try { data.WaitOne(200); } catch { break; }
            }
        }
    }
    static void Status(NetworkStream ns, int code, string reason)
    {
        var b = Encoding.ASCII.GetBytes("HTTP/1.1 " + code.ToString(CultureInfo.InvariantCulture) + " " + reason + "\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        ns.Write(b, 0, b.Length);
    }
    static string ReadHead(NetworkStream ns)
    {
        var ms = new MemoryStream(); var buf = new byte[1024];
        while (ms.Length < 8192)
        {
            int n; try { n = ns.Read(buf, 0, buf.Length); } catch { return null; }
            if (n <= 0) return null;
            ms.Write(buf, 0, n);
            var a = ms.ToArray();
            for (int i = 0; i + 3 < a.Length; i++) if (a[i] == '\r' && a[i + 1] == '\n' && a[i + 2] == '\r' && a[i + 3] == '\n') return Encoding.ASCII.GetString(a, 0, i);
        }
        return null;
    }
    static bool Req(string head, out string method, out string path)
    {
        method = ""; path = "";
        if (string.IsNullOrEmpty(head)) return false;
        int nl = head.IndexOf('\r'); string line = nl >= 0 ? head.Substring(0, nl) : head;
        var parts = line.Split(' '); if (parts.Length < 2) return false;
        method = parts[0].ToUpperInvariant(); path = parts[1];
        int q = path.IndexOf('?'); if (q >= 0) path = path.Substring(0, q);
        if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        { Uri u; if (Uri.TryCreate(path, UriKind.Absolute, out u)) path = u.AbsolutePath; }
        return path.Length > 0;
    }
}

[ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IRadioMfAttr
{
    // IMFAttributes slots 3..26, then SetUnknown at slot 27.
    void A0(); void A1(); void A2(); void A3(); void A4(); void A5(); void A6(); void A7();
    void A8(); void A9(); void A10(); void A11(); void A12(); void A13(); void A14();
    void A15(); void A16(); void A17(); void A18(); void A19(); void A20(); void A21();
    void A22(); void A23();
    [PreserveSig] int SetUnknown(ref Guid key, IntPtr unk);
}
[ComImport, Guid("B44392DA-499B-446b-A4CB-005FEAD0E6D5")] class RadioMfFactory { }
[ComImport, Guid("4D645ACE-26AA-4688-9BE1-DF3516990B93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IRadioMfFactory
{
    [PreserveSig] int CreateInstance(uint flags, IntPtr attr, out IntPtr engine);
    void T(); void E();
}
[ComImport, Guid("fee7c112-e776-42b5-9bbf-0048524e2bd5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IRadioMfNotify
{
    [PreserveSig] int EventNotify(uint ev, IntPtr p1, uint p2);
}
[ComVisible(true), ClassInterface(ClassInterfaceType.None), Guid("7f3c1a2e-6b54-4d8e-9c11-2a6e8b4d0f71")]
public sealed class RadioMfNotify : IRadioMfNotify
{
    public Action<uint, uint> On;
    public int EventNotify(uint ev, IntPtr p1, uint p2) { try { var f = On; if (f != null) f(ev, p2); } catch { } return 0; }
}

static class RadioMf
{
    public static int Engines;
    const int SlotNet = 8, SlotLoad = 12, SlotReady = 14, SlotAuto = 29, SlotPlay = 32, SlotPause = 33, SlotGetVol = 36, SlotSetVol = 37, SlotStop = 42;
    static readonly Guid Callback = new Guid("c60381b8-83a4-41f8-a3d0-de05076849a9");
    static int platform;
    [DllImport("mfplat.dll", ExactSpelling = true)] static extern int MFStartup(uint v, uint f);
    [DllImport("mfplat.dll", ExactSpelling = true)] static extern int MFShutdown();
    [DllImport("mfplat.dll", ExactSpelling = true)] static extern int MFCreateAttributes(out IntPtr p, uint n);
    [DllImport("user32.dll")] static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint remove);
    [DllImport("user32.dll")] static extern bool TranslateMessage(ref MSG m);
    [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG m);
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Hr0Fn(IntPtr s);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int HrIFn(IntPtr s, int v);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int HrDFn(IntPtr s, double v);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int HrBFn(IntPtr s, IntPtr b);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int RetIFn(IntPtr s);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate double RetDFn(IntPtr s);
    public static void Startup()
    {
        if (Interlocked.Increment(ref platform) == 1)
        {
            int hr = MFStartup(0x00020070, 1);   // MF_VERSION, MFSTARTUP_NOSOCKET (the process already owns Winsock)
            if (hr < 0) { Interlocked.Decrement(ref platform); Marshal.ThrowExceptionForHR(hr); }
        }
    }
    public static void PlatformDown() { if (Interlocked.Decrement(ref platform) == 0) { try { MFShutdown(); } catch { } } }
    static IntPtr Slot(IntPtr o, int slot) { return Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), slot * IntPtr.Size); }
    public static int SetVol(IntPtr o, double v) { return ((HrDFn)Marshal.GetDelegateForFunctionPointer(Slot(o, SlotSetVol), typeof(HrDFn)))(o, v); }
    public static double GetVol(IntPtr o) { return ((RetDFn)Marshal.GetDelegateForFunctionPointer(Slot(o, SlotGetVol), typeof(RetDFn)))(o); }
    public static int Source(IntPtr o, string url)
    {
        IntPtr b = Marshal.StringToBSTR(url ?? "");
        try { return ((HrBFn)Marshal.GetDelegateForFunctionPointer(Slot(o, 6), typeof(HrBFn)))(o, b); }
        finally { Marshal.FreeBSTR(b); }
    }
    public static int Load(IntPtr o) { return ((Hr0Fn)Marshal.GetDelegateForFunctionPointer(Slot(o, SlotLoad), typeof(Hr0Fn)))(o); }
    public static int Play(IntPtr o) { return ((Hr0Fn)Marshal.GetDelegateForFunctionPointer(Slot(o, SlotPlay), typeof(Hr0Fn)))(o); }
    public static int Pause(IntPtr o) { return ((Hr0Fn)Marshal.GetDelegateForFunctionPointer(Slot(o, SlotPause), typeof(Hr0Fn)))(o); }
    public static int AutoPlay(IntPtr o) { return ((HrIFn)Marshal.GetDelegateForFunctionPointer(Slot(o, SlotAuto), typeof(HrIFn)))(o, 1); }
    public static int Ready(IntPtr o) { return ((RetIFn)Marshal.GetDelegateForFunctionPointer(Slot(o, SlotReady), typeof(RetIFn)))(o) & 0xFFFF; }
    public static int Net(IntPtr o) { return ((RetIFn)Marshal.GetDelegateForFunctionPointer(Slot(o, SlotNet), typeof(RetIFn)))(o) & 0xFFFF; }
    public static void Pump()
    {
        MSG m; int g = 0;
        while (g++ < 32 && PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) { TranslateMessage(ref m); DispatchMessage(ref m); }
    }
    public static IntPtr Open(RadioMfNotify notify)
    {
        IntPtr attr = IntPtr.Zero, unk = IntPtr.Zero, engine = IntPtr.Zero;
        object factory = null, attrRc = null; bool up = false;
        try
        {
            Startup(); up = true;
            int hr = MFCreateAttributes(out attr, 4);
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            unk = Marshal.GetIUnknownForObject(notify);
            attrRc = Marshal.GetObjectForIUnknown(attr);
            Guid cb = Callback;
            hr = ((IRadioMfAttr)attrRc).SetUnknown(ref cb, unk);
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            factory = new RadioMfFactory();
            hr = ((IRadioMfFactory)factory).CreateInstance(0x9, attr, out engine);   // AUDIOONLY | REAL_TIME_MODE
            if (hr < 0 || engine == IntPtr.Zero) Marshal.ThrowExceptionForHR(hr < 0 ? hr : unchecked((int)0x80004005));
            Interlocked.Increment(ref Engines);
            return engine;
        }
        catch
        {
            if (engine != IntPtr.Zero) { try { Marshal.Release(engine); } catch { } engine = IntPtr.Zero; }
            if (up) PlatformDown();
            throw;
        }
        finally
        {
            if (unk != IntPtr.Zero) try { Marshal.Release(unk); } catch { }
            if (attrRc != null) try { Marshal.ReleaseComObject(attrRc); } catch { }
            if (attr != IntPtr.Zero) try { Marshal.Release(attr); } catch { }
            if (factory != null) try { Marshal.ReleaseComObject(factory); } catch { }
        }
    }
    public static void Close(IntPtr engine)
    {
        if (engine == IntPtr.Zero) return;
        try { ((Hr0Fn)Marshal.GetDelegateForFunctionPointer(Slot(engine, SlotStop), typeof(Hr0Fn)))(engine); } catch { }
        try { Marshal.Release(engine); } catch { }
        Interlocked.Decrement(ref Engines);
        PlatformDown();
    }
    public static bool Probe(out string err)
    {
        err = "";
        string e = ""; bool ok = false;
        var done = new ManualResetEvent(false);
        var t = new Thread(delegate ()
        {
            try { ok = ProbeCore(out e); }
            catch (Exception ex) { e = ex.GetType().Name + ": " + ex.Message; ok = false; }
            done.Set();
        });
        t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Name = "radio-mf-probe"; t.Start();
        if (!done.WaitOne(8000)) { err = "timeout"; try { done.Close(); } catch { } return false; }
        try { done.Close(); } catch { }
        err = e; return ok;
    }
    static bool ProbeCore(out string err)
    {
        err = ""; RadioMfNotify n = new RadioMfNotify(); IntPtr e = IntPtr.Zero;
        try
        {
            e = Open(n);
            int hr = SetVol(e, 0);
            if (hr < 0) { err = "vol " + hr.ToString("X8"); return false; }
            for (int i = 0; i < 5; i++) Pump();
            double v = GetVol(e);
            if (v > 0.02) { err = "volread " + v.ToString(CultureInfo.InvariantCulture); return false; }
            return true;
        }
        catch (Exception ex) { err = ex.GetType().Name + ": " + ex.Message; return false; }
        finally { if (e != IntPtr.Zero) Close(e); n = null; }
    }
}

sealed class RadioSession
{
    public static int Alive;
    public static Func<string, string> TestFetch;
    public static Func<byte[]> TestBytes;
    public static bool TestNoAudio;
    public string Url, RelayUrl;
    public volatile bool Dead;
    public volatile HttpWebRequest Inflight;
    public int Volume;
    static readonly List<RadioSession> live = new List<RadioSession>();
    static RadioSession() { try { HardExit.BeforeExit(delegate { StopAll(); }); } catch { } }
    Dispatcher disp; Action<string> onState; string shown;
    RadioRelay relay; Thread run, engThread; ManualResetEvent engReady, wake;
    volatile IntPtr eng; RadioMfNotify notify; readonly Queue<Action> q = new Queue<Action>();
    readonly object gate = new object();
    volatile int mfEvent; DateTime openedAt; int volApplied = -1; bool reported; MediaPlayer wpf;
    [DllImport("ole32.dll")] static extern int CoInitializeEx(IntPtr p, uint c);
    [DllImport("ole32.dll")] static extern void CoUninitialize();
    public static int Clamp(int v) { if (v < 0) return 0; if (v > 100) return 100; return v; }
    public static RadioSession Start(string url, int volume, Dispatcher d, Action<string> onState)
    {
        var s = new RadioSession();
        s.Url = url ?? ""; s.Volume = Clamp(volume); s.disp = d; s.onState = onState;
        lock (live) live.Add(s);
        Interlocked.Increment(ref Alive);
        s.run = new Thread(s.Run); s.run.IsBackground = true; s.run.Name = "radio"; s.run.Start();
        return s;
    }
    public void SetVolume(int v)
    {
        Volume = Clamp(v);
        var p = wpf;
        if (p != null) Ui(delegate { try { if (wpf != null) wpf.Volume = Volume / 100.0; } catch { } });
        if (wake != null) try { wake.Set(); } catch { }
    }
    public void Stop() { Signal(); }
    public void StopWait() { Stop(); Join(2500); }
    public static void StopAll()
    {
        RadioSession[] a; lock (live) a = live.ToArray();
        foreach (var s in a) { try { s.StopWait(); } catch { } }
    }
    void Signal()
    {
        Dead = true;
        var r = Inflight; Inflight = null; if (r != null) try { r.Abort(); } catch { }
        var rel = relay; if (rel != null) try { rel.Stop(); } catch { }
        if (wake != null) try { wake.Set(); } catch { }
        CloseWpf();
    }
    void Join(int ms)
    {
        if (run != null && run != Thread.CurrentThread) try { run.Join(ms); } catch { }
        if (engThread != null && engThread != Thread.CurrentThread) try { engThread.Join(ms); } catch { }
    }
    void Run()
    {
        try
        {
            string kind;
            string play = RadioLists.Resolve(Url, FetchText, out kind);
            if (Dead) return;
            if (play == null) { Fail(); return; }
            if (kind == "hls")
            {
                bool pumped = false;
                try { pumped = PumpHls(play); } catch (Exception ex) { if (!Dead) Crash.Log("radio-hls", ex); }
                if (!pumped && !Dead) StartOut(play);
                while (!Dead) Thread.Sleep(50);
            }
            else Direct(play, 0);
        }
        catch (Exception ex) { if (!Dead) { Crash.Log("radio", ex); Fail(); } }
        finally
        {
            try { Signal(); } catch { }
            lock (live) live.Remove(this);
            Interlocked.Decrement(ref Alive);
        }
    }
    string FetchText(string u)
    {
        var t = TestFetch;
        if (t != null) { string s = t(u); if (s == null) throw new Exception("offline"); return s; }
        return RadioHttp.Text(u, this);
    }
    void Direct(string url, int depth)
    {
        if (Dead) return;
        if (depth > 4) { Fail(); return; }
        var tb = TestBytes;
        if (tb != null) { Serve(tb()); return; }
        int fails = 0; bool started = false;
        while (!Dead)
        {
            try
            {
                int hand = ReadStream(url, depth, ref started);
                if (hand == 1) return;
                if (hand == 2) { Fail(); return; }
                fails = 0;
                if (Dead) return;
            }
            catch (Exception ex)
            {
                if (Dead) return;
                fails++; Crash.Log("radio-net", ex);
                if (!started && fails >= 2) { Fail(); return; }
                if (fails >= 5) { Fail(); return; }
            }
            for (int i = 0; i < 8 && !Dead; i++) Thread.Sleep(50);
        }
    }
    void Serve(byte[] data)
    {
        if (data == null) data = new byte[0];
        string ext = RadioType.Ext("", "", data, data.Length);
        relay = RadioRelay.Open(ext, RadioType.Mime(ext));
        RelayUrl = relay.Url;
        if (data.Length > 0) relay.Write(data, data.Length);
        StartOut(relay.Url);
        while (!Dead) Thread.Sleep(40);
    }
    // 0 = stream ended (caller may reconnect), 1 = handed off, 2 = not audio
    int ReadStream(string url, int depth, ref bool started)
    {
        var rq = RadioHttp.Make(url, false);
        Inflight = rq;
        if (Dead) { try { rq.Abort(); } catch { } return 1; }
        HttpWebResponse resp = null;
        try
        {
            resp = (HttpWebResponse)rq.GetResponse();
            int code = (int)resp.StatusCode;
            if (code < 200 || code >= 300) return 0;
            string ct = resp.ContentType ?? "";
            string finalUrl = resp.ResponseUri != null ? resp.ResponseUri.AbsoluteUri : url;
            var src = resp.GetResponseStream(); if (src == null) return 0;
            var buf = new byte[16384]; var clean = new byte[16384];
            int n = src.Read(buf, 0, buf.Length);
            if (n <= 0) return 0;
            if (buf[0] == '<') return 2;
            if (IsList(ct, buf, n))
            {
                var ms = new MemoryStream(); ms.Write(buf, 0, n); long tot = n;
                while (!Dead && tot < 1024 * 1024 && (n = src.Read(buf, 0, buf.Length)) > 0) { ms.Write(buf, 0, n); tot += n; }
                string body = Encoding.UTF8.GetString(ms.ToArray());
                var done = resp; resp = null; Inflight = null;
                try { done.Close(); } catch { }
                if (RadioLists.IsHls(body))
                {
                    bool pumped = false;
                    try { pumped = PumpHlsBody(finalUrl, body); } catch (Exception ex) { if (!Dead) Crash.Log("radio-hls", ex); }
                    if (!pumped && !Dead) StartOut(finalUrl);
                    while (!Dead) Thread.Sleep(50);
                    return 1;
                }
                string next = RadioLists.FirstStream(body, finalUrl);
                if (next == null) return 2;
                Direct(next, depth + 1);
                return 1;
            }
            int meta = 0; string im = resp.Headers["icy-metaint"]; int.TryParse((im ?? "").Trim(), out meta);
            var icy = new RadioIcy(meta);
            int c = icy.Strip(buf, n, clean);
            byte[] sniffed = c > 0 ? clean : buf; int sn = c > 0 ? c : n;
            string ext = RadioType.Ext(ct, finalUrl, sniffed, sn);
            if (relay == null) { relay = RadioRelay.Open(ext, RadioType.Mime(ext)); RelayUrl = relay.Url; }
            if (c > 0) relay.Write(clean, c);
            if (!started) { started = true; StartOut(relay.Url); }
            while (!Dead && (n = src.Read(buf, 0, buf.Length)) > 0)
            {
                c = icy.Strip(buf, n, clean);
                if (c > 0 && relay != null) relay.Write(clean, c);
            }
            return Dead ? 1 : 0;
        }
        finally { Inflight = null; if (resp != null) try { resp.Close(); } catch { } }
    }
    static bool IsList(string ct, byte[] b, int n)
    {
        string c = (ct ?? "").ToLowerInvariant();
        if (c.IndexOf("mpegurl") >= 0 || c.IndexOf("scpls") >= 0 || c.IndexOf("apple.mpegurl") >= 0) return true;
        return RadioLists.LooksLikePlaylist(b, n);
    }
    bool PumpHls(string url)
    {
        try { return PumpHlsBody(url, FetchText(url)); }
        catch (Exception ex) { if (!Dead) Crash.Log("radio-hls", ex); return relay != null; }
    }
    bool PumpHlsBody(string url, string body)
    {
        if (Dead || string.IsNullOrEmpty(body) || !RadioLists.IsHls(body)) return false;
        if (RadioLists.IsMaster(body))
        {
            string v = RadioLists.PickVariant(body, url); if (v == null) return false;
            url = v; body = FetchText(url);
            if (string.IsNullOrEmpty(body) || RadioLists.IsMaster(body)) return false;
        }
        int target; bool end;
        var segs = RadioLists.Segments(body, url, out target, out end);
        if (segs.Count == 0) return false;
        int start = end ? 0 : Math.Max(0, segs.Count - 2);
        if (RadioType.Fmp4(segs[start].Url)) return false;
        byte[] first = RadioHttp.Bytes(segs[start].Url, 8 * 1024 * 1024, this);
        if (Dead) return true;
        var ts = new RadioTs();
        byte[] audio; string ext;
        if (!Decode(first, ts, out audio, out ext)) return false;
        relay = RadioRelay.Open(ext, RadioType.Mime(ext));
        RelayUrl = relay.Url;
        if (audio != null && audio.Length > 0) relay.Write(audio, audio.Length);
        StartOut(relay.Url);
        int next = segs[start].Seq + 1; int lead = 0; int spins = 0;
        while (!Dead && spins++ < 100000)
        {
            string body2; int target2; bool end2;
            try { body2 = FetchText(url); } catch { if (Dead) break; Thread.Sleep(400); continue; }
            var list = RadioLists.Segments(body2, url, out target2, out end2);
            bool any = false;
            foreach (var seg in list)
            {
                if (Dead) break;
                if (seg.Seq < next) continue;
                any = true;
                if (RadioType.Fmp4(seg.Url)) continue;
                byte[] raw = null;
                try { raw = RadioHttp.Bytes(seg.Url, 8 * 1024 * 1024, this); } catch { if (Dead) break; continue; }
                if (raw == null || raw.Length == 0) continue;
                byte[] piece; string ignore;
                if (!Decode(raw, ts, out piece, out ignore)) piece = raw[0] == 0x47 ? null : raw;
                if (piece != null && piece.Length > 0 && relay != null) relay.Write(piece, piece.Length);
                next = seg.Seq + 1; lead++;
                if (lead > 1) SleepMs(seg.Dur > 0 ? (int)(seg.Dur * 1000) - 150 : target2 * 500);
            }
            if (end2 && !any) break;
            if (!any) SleepMs(Math.Min(target2, 4) * 250);
        }
        if (relay != null) relay.End();
        return true;
    }
    static bool Decode(byte[] b, RadioTs ts, out byte[] audio, out string ext)
    {
        audio = null; ext = ".aac";
        if (b == null || b.Length < 4) return false;
        if (b[0] == 0x47)
        {
            audio = ts.Push(b, b.Length);
            if (ts.AudioPid < 0 || ts.StreamType == 0x11 || audio == null || audio.Length == 0) return false;
            ext = (ts.StreamType == 0x03 || ts.StreamType == 0x04) ? ".mp3" : ".aac";
            return true;
        }
        if (b[0] == 'I' && b[1] == 'D' && b[2] == '3') { audio = b; ext = ".mp3"; return true; }
        if (b[0] == 0xFF && (b[1] & 0xE0) == 0xE0) { ext = ((b[1] >> 1) & 3) == 0 ? ".aac" : ".mp3"; audio = b; return true; }
        return false;
    }
    void SleepMs(int ms)
    {
        if (ms < 80) ms = 80; if (ms > 12000) ms = 12000;
        for (int i = 0; i < ms && !Dead; i += 50) Thread.Sleep(50);
    }
    void StartOut(string playUrl)
    {
        if (Dead || string.IsNullOrEmpty(playUrl)) return;
        if (TestNoAudio) { Post("play"); return; }
        EnsureEngine();
        if (engReady == null || !engReady.WaitOne(8000) || eng == IntPtr.Zero) { StartWpf(playUrl); return; }
        Enqueue(delegate
        {
            if (Dead || eng == IntPtr.Zero) return;
            try
            {
                RadioMf.AutoPlay(eng);
                RadioMf.SetVol(eng, Volume / 100.0); volApplied = Volume;
                int hr = RadioMf.Source(eng, playUrl);
                if (hr < 0) { Fail(); return; }
                RadioMf.Load(eng);
                openedAt = DateTime.UtcNow;
                hr = RadioMf.Play(eng);
                if (hr < 0) Fail();
            }
            catch (Exception ex) { Crash.Log("radio-mf", ex); Fail(); }
        });
    }
    void EnsureEngine()
    {
        if (engThread != null) return;
        engReady = new ManualResetEvent(false);
        wake = new ManualResetEvent(false);
        notify = new RadioMfNotify();
        notify.On = delegate (uint ev, uint hr) { mfEvent = (int)ev; if (wake != null) try { wake.Set(); } catch { } };
        engThread = new Thread(EngineLoop); engThread.IsBackground = true; engThread.Name = "radio-mf";
        engThread.SetApartmentState(ApartmentState.STA); engThread.Start();
    }
    void EngineLoop()
    {
        int co = -1;
        try { co = CoInitializeEx(IntPtr.Zero, 2); } catch { }
        try
        {
            try { eng = RadioMf.Open(notify); } catch (Exception ex) { Crash.Log("radio-mf", ex); eng = IntPtr.Zero; }
            if (engReady != null) engReady.Set();
            while (!Dead)
            {
                try { RadioMf.Pump(); } catch { }
                Action a = null; lock (q) { if (q.Count > 0) a = q.Dequeue(); }
                if (a != null) { try { a(); } catch (Exception ex) { Crash.Log("radio-mf", ex); } }
                if (!Dead && eng != IntPtr.Zero && volApplied != Volume) { try { RadioMf.SetVol(eng, Volume / 100.0); volApplied = Volume; } catch { } }
                if (!Dead && eng != IntPtr.Zero && !reported) Poll();
                if (Dead) break;
                if (wake != null) try { wake.WaitOne(80); } catch { break; }
            }
        }
        finally
        {
            IntPtr e = eng; eng = IntPtr.Zero;
            if (e != IntPtr.Zero) { try { RadioMf.Close(e); } catch { } }
            if (co >= 0) try { CoUninitialize(); } catch { }
            if (engReady != null) try { engReady.Set(); } catch { }
        }
    }
    void Poll()
    {
        int ev = mfEvent;
        if (ev == 5) { reported = true; Fail(); return; }   // MF_MEDIA_ENGINE_EVENT_ERROR
        int ready = 0, net = 0;
        try { ready = RadioMf.Ready(eng); net = RadioMf.Net(eng); } catch { return; }
        if (ev == 13 || ev == 14 || ev == 15 || ev == 11 || ready >= 2) { reported = true; Post("play"); return; }
        bool late = openedAt != DateTime.MinValue && (DateTime.UtcNow - openedAt).TotalSeconds > 4;
        if (late && (net == 3 || ev == 19)) { reported = true; Fail(); }
    }
    void Enqueue(Action a) { lock (q) q.Enqueue(a); if (wake != null) try { wake.Set(); } catch { } }
    void StartWpf(string playUrl)
    {
        var d = disp;
        if (d == null) { Fail(); return; }
        try
        {
            if (d.CheckAccess()) OpenWpf(playUrl);
            else d.BeginInvoke(new Action(delegate { OpenWpf(playUrl); }));
        }
        catch (Exception ex) { Crash.Log("radio-wpf", ex); Fail(); }
    }
    void OpenWpf(string playUrl)
    {
        if (Dead) return;
        try
        {
            var p = new MediaPlayer(); wpf = p;
            p.MediaOpened += delegate { if (!Dead) Post("play"); };
            p.MediaFailed += delegate { if (!Dead) Fail(); };
            p.Volume = Volume / 100.0;
            p.Open(new Uri(playUrl));
            p.Play();
        }
        catch (Exception ex) { Crash.Log("radio-wpf", ex); Fail(); }
    }
    void CloseWpf()
    {
        var p = wpf; wpf = null; if (p == null) return;
        Ui(delegate { try { p.Stop(); p.Close(); } catch { } });
    }
    void Ui(Action a)
    {
        var d = disp; if (d == null) { try { a(); } catch { } return; }
        try { if (d.CheckAccess()) a(); else d.BeginInvoke(a); } catch { }
    }
    void Post(string st)
    {
        if (Dead && st != "err") return;
        lock (gate) { if (shown == st) return; shown = st; }
        var d = disp; var cb = onState; if (d == null || cb == null) return;
        try { d.BeginInvoke(new Action(delegate { try { cb(st); } catch (Exception ex) { Crash.Log("radio", ex); } })); } catch { }
    }
    void Fail()
    {
        if (Dead) return;
        Post("err");
        Signal();
    }
}
