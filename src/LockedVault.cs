using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// ---------------------------------------------------------------- v0.11 locked folders
// A locked folder keeps its item list (names, paths, icons) and every file dragged into it inside an encrypted vault:
//   %LOCALAPPDATA%\DeskPods\vaults\<folder id>\vault.json   - header: KDF parameters + the master key sealed with the password (and optionally Windows Hello)
//   %LOCALAPPDATA%\DeskPods\vaults\<folder id>\index.dpv    - the item list, AES-256-GCM
//   %LOCALAPPDATA%\DeskPods\vaults\<folder id>\files\*.dpv  - the files, AES-256-GCM in 1 MiB chunks (tamper / truncation / reorder proof)
// The password is never stored. A random 256-bit master key encrypts everything; the password (PBKDF2-HMAC-SHA256, 600,000 rounds)
// only unwraps that key, so changing the password re-wraps 32 bytes instead of re-encrypting every file. See docs/LOCKED-FOLDERS.md.
public class VaultHeader
{
    public int v { get; set; }
    public string kdf { get; set; }
    public int iter { get; set; }
    public string salt { get; set; }
    public string pwWrap { get; set; }
    public string helloKey { get; set; }
    public string helloWrap { get; set; }
    public VaultHeader() { v = 1; kdf = "PBKDF2-HMAC-SHA256"; helloKey = ""; helloWrap = ""; }
}
public class VaultEntry
{
    public string id { get; set; }
    public string kind { get; set; }     // "file" = encrypted inside the vault | "ref" = a program that stays where it is (only its name and path are hidden)
    public string name { get; set; }
    public string path { get; set; }     // ref: the program
    public string file { get; set; }     // file: the original file name (with its extension)
    public long size { get; set; }
    public string sha { get; set; }      // file: SHA-256 of the plain content
    public string png { get; set; }      // the item's icon (PNG, base64), so no icon cache on disk shows what is inside
    public string icon { get; set; }     // a custom icon chosen in DeskPods
    public int uses { get; set; }
}
// a file encrypted on a background thread, waiting to be added to the index on the UI thread
public class VaultPrep { public string Path, Name; public VaultEntry Entry; public bool Ref, Skip; public long SrcSize; public DateTime SrcTime; }
public class VaultIndex { public int v { get; set; } public List<VaultEntry> items { get; set; } public VaultIndex() { v = 1; items = new List<VaultEntry>(); } }

// wrong password, wrong Hello key or damaged / modified data (the AES-GCM tag did not match)
public class VaultAuthException : Exception { public VaultAuthException() : base("wrong password or damaged data") { } public VaultAuthException(string m) : base(m) { } }

// ---- AES-256-GCM and PBKDF2 from Windows CNG (bcrypt.dll): built into Windows, nothing to install
static class VaultCrypto
{
    public const int KeyLen = 32, NonceLen = 12, TagLen = 16, SaltLen = 16, Chunk = 1 << 20;
    public const int DefaultIter = 600000;
    public const int TagMismatch = unchecked((int)0xC000A002);
    [StructLayout(LayoutKind.Sequential)]
    struct AuthInfo
    {
        public int cbSize, dwInfoVersion;
        public IntPtr pbNonce; public int cbNonce;
        public IntPtr pbAuthData; public int cbAuthData;
        public IntPtr pbTag; public int cbTag;
        public IntPtr pbMacContext; public int cbMacContext;
        public int cbAAD; public long cbData; public int dwFlags;
    }
    [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)] static extern int BCryptOpenAlgorithmProvider(out IntPtr phAlgorithm, string pszAlgId, string pszImplementation, int dwFlags);
    [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)] static extern int BCryptSetProperty(IntPtr hObject, string pszProperty, byte[] pbInput, int cbInput, int dwFlags);
    [DllImport("bcrypt.dll")] static extern int BCryptGenerateSymmetricKey(IntPtr hAlgorithm, out IntPtr phKey, IntPtr pbKeyObject, int cbKeyObject, byte[] pbSecret, int cbSecret, int dwFlags);
    [DllImport("bcrypt.dll")] static extern int BCryptEncrypt(IntPtr hKey, byte[] pbInput, int cbInput, ref AuthInfo pPaddingInfo, byte[] pbIV, int cbIV, byte[] pbOutput, int cbOutput, out int pcbResult, int dwFlags);
    [DllImport("bcrypt.dll")] static extern int BCryptDecrypt(IntPtr hKey, byte[] pbInput, int cbInput, ref AuthInfo pPaddingInfo, byte[] pbIV, int cbIV, byte[] pbOutput, int cbOutput, out int pcbResult, int dwFlags);
    [DllImport("bcrypt.dll")] static extern int BCryptDestroyKey(IntPtr hKey);
    [DllImport("bcrypt.dll")] static extern int BCryptDeriveKeyPBKDF2(IntPtr hPrf, byte[] pbPassword, int cbPassword, byte[] pbSalt, int cbSalt, ulong cIterations, byte[] pbDerivedKey, int cbDerivedKey, int dwFlags);
    static IntPtr gcmAlg, hmacAlg; static readonly object gate = new object();
    static readonly RandomNumberGenerator rng = RandomNumberGenerator.Create();
    static void Check(int st, string what) { if (st != 0) throw new CryptographicException(what + " failed (0x" + st.ToString("X8") + ")"); }
    static IntPtr Gcm()
    {
        lock (gate)
        {
            if (gcmAlg == IntPtr.Zero)
            {
                IntPtr h; Check(BCryptOpenAlgorithmProvider(out h, "AES", null, 0), "AES provider");
                var mode = Encoding.Unicode.GetBytes("ChainingModeGCM\0"); Check(BCryptSetProperty(h, "ChainingMode", mode, mode.Length, 0), "GCM mode");
                gcmAlg = h;
            }
            return gcmAlg;
        }
    }
    static IntPtr Hmac() { lock (gate) { if (hmacAlg == IntPtr.Zero) { IntPtr h; Check(BCryptOpenAlgorithmProvider(out h, "SHA256", null, 8), "HMAC provider"); hmacAlg = h; } return hmacAlg; } }
    public static byte[] Random(int n) { var b = new byte[n]; lock (rng) rng.GetBytes(b); return b; }
    public static string NewId() { var b = Random(8); var sb = new StringBuilder(); foreach (var x in b) sb.Append(x.ToString("x2")); return sb.ToString(); }
    public static string Hex(byte[] b) { var sb = new StringBuilder(); foreach (var x in b) sb.Append(x.ToString("x2")); return sb.ToString(); }
    public static void Wipe(byte[] b) { if (b != null) Array.Clear(b, 0, b.Length); }

    public static byte[] Pbkdf2(string password, byte[] salt, int iter)
    {
        var pw = Encoding.UTF8.GetBytes((password ?? "").Normalize(NormalizationForm.FormC));
        var key = new byte[KeyLen];
        try { Check(BCryptDeriveKeyPBKDF2(Hmac(), pw, pw.Length, salt, salt.Length, (ulong)iter, key, key.Length, 0), "PBKDF2"); }
        finally { Wipe(pw); }
        return key;
    }
    // one AES-256-GCM operation; decrypt throws VaultAuthException when the tag does not match (wrong key or modified data)
    static byte[] Run(bool enc, byte[] key, byte[] nonce, byte[] input, int len, byte[] aad, byte[] tag)
    {
        if (key == null || key.Length != KeyLen) throw new ArgumentException("key");
        IntPtr hKey; Check(BCryptGenerateSymmetricKey(Gcm(), out hKey, IntPtr.Zero, 0, key, key.Length, 0), "AES key");
        var a = aad ?? new byte[0];
        var hn = GCHandle.Alloc(nonce, GCHandleType.Pinned); var ha = GCHandle.Alloc(a, GCHandleType.Pinned); var ht = GCHandle.Alloc(tag, GCHandleType.Pinned);
        try
        {
            var info = new AuthInfo();
            info.cbSize = Marshal.SizeOf(typeof(AuthInfo)); info.dwInfoVersion = 1;
            info.pbNonce = hn.AddrOfPinnedObject(); info.cbNonce = nonce.Length;
            if (a.Length > 0) { info.pbAuthData = ha.AddrOfPinnedObject(); info.cbAuthData = a.Length; }
            info.pbTag = ht.AddrOfPinnedObject(); info.cbTag = tag.Length;
            var output = new byte[Math.Max(1, len)]; int got;
            var inp = input.Length == 0 ? new byte[1] : input;
            int st = enc ? BCryptEncrypt(hKey, inp, len, ref info, null, 0, output, len, out got, 0)
                         : BCryptDecrypt(hKey, inp, len, ref info, null, 0, output, len, out got, 0);
            if (!enc && st == TagMismatch) throw new VaultAuthException();
            Check(st, enc ? "AES-GCM encrypt" : "AES-GCM decrypt");
            if (output.Length != len) { var o2 = new byte[len]; Buffer.BlockCopy(output, 0, o2, 0, len); return o2; }
            return output;
        }
        finally { hn.Free(); ha.Free(); ht.Free(); BCryptDestroyKey(hKey); }
    }
    public static byte[] EncryptRaw(byte[] key, byte[] nonce, byte[] plain, byte[] aad, byte[] tag) { return Run(true, key, nonce, plain, plain.Length, aad, tag); }   // selftest (NIST vector)
    // small blob: [1][nonce 12][cipher][tag 16]
    public static byte[] Seal(byte[] key, byte[] plain, string aad)
    {
        var nonce = Random(NonceLen); var tag = new byte[TagLen];
        var ct = Run(true, key, nonce, plain, plain.Length, Encoding.UTF8.GetBytes(aad), tag);
        var o = new byte[1 + NonceLen + ct.Length + TagLen]; o[0] = 1;
        Buffer.BlockCopy(nonce, 0, o, 1, NonceLen); Buffer.BlockCopy(ct, 0, o, 1 + NonceLen, ct.Length); Buffer.BlockCopy(tag, 0, o, 1 + NonceLen + ct.Length, TagLen);
        return o;
    }
    public static byte[] Open(byte[] key, byte[] blob, string aad)
    {
        if (blob == null || blob.Length < 1 + NonceLen + TagLen || blob[0] != 1) throw new VaultAuthException("damaged data");
        var nonce = new byte[NonceLen]; Buffer.BlockCopy(blob, 1, nonce, 0, NonceLen);
        int n = blob.Length - 1 - NonceLen - TagLen; var ct = new byte[n]; Buffer.BlockCopy(blob, 1 + NonceLen, ct, 0, n);
        var tag = new byte[TagLen]; Buffer.BlockCopy(blob, 1 + NonceLen + n, tag, 0, TagLen);
        return Run(false, key, nonce, ct, n, Encoding.UTF8.GetBytes(aad), tag);
    }

    // ---- files: "DPVF" 1 [nonce prefix 8] then chunks [plain length 4][cipher][tag 16]; nonce = prefix + chunk number,
    // the associated data binds folder, file, chunk number and "last chunk", so swapping, reordering or cutting chunks fails
    static readonly byte[] Magic = Encoding.ASCII.GetBytes("DPVF");
    static byte[] ChunkAad(string folderId, string fileId, uint i, bool last) { return Encoding.UTF8.GetBytes("DeskPods/file/v1|" + folderId + "|" + fileId + "|" + i + "|" + (last ? "1" : "0")); }
    static byte[] ChunkNonce(byte[] prefix, uint i) { var n = new byte[NonceLen]; Buffer.BlockCopy(prefix, 0, n, 0, 8); n[8] = (byte)(i >> 24); n[9] = (byte)(i >> 16); n[10] = (byte)(i >> 8); n[11] = (byte)i; return n; }
    static int ReadFull(Stream s, byte[] b, int want)
    {
        int got = 0; while (got < want) { int r = s.Read(b, got, want - got); if (r <= 0) break; got += r; }
        return got;
    }
    public static void EncryptStream(byte[] key, string folderId, string fileId, Stream src, Stream dst, out string sha, out long size)
    {
        var prefix = Random(8);
        dst.Write(Magic, 0, 4); dst.WriteByte(1); dst.Write(prefix, 0, 8);
        size = 0;
        using (var h = SHA256.Create())
        {
            var buf = new byte[Chunk]; var next = new byte[Chunk];
            int n = ReadFull(src, buf, Chunk); uint i = 0;
            while (true)
            {
                int m = n == Chunk ? ReadFull(src, next, Chunk) : 0;
                bool last = m == 0;
                h.TransformBlock(buf, 0, n, null, 0); size += n;
                var tag = new byte[TagLen];
                var ct = Run(true, key, ChunkNonce(prefix, i), buf, n, ChunkAad(folderId, fileId, i, last), tag);
                dst.Write(BitConverter.GetBytes(n), 0, 4); dst.Write(ct, 0, n); dst.Write(tag, 0, TagLen);
                if (last) break;
                var t = buf; buf = next; next = t; n = m; i++;
            }
            h.TransformFinalBlock(new byte[0], 0, 0); sha = Hex(h.Hash);
            Wipe(buf); Wipe(next);
        }
    }
    // dst may be null (verify only); returns the SHA-256 of the plain content; throws VaultAuthException on any tampering
    public static string DecryptStream(byte[] key, string folderId, string fileId, Stream src, Stream dst)
    {
        var head = new byte[13];
        if (ReadFull(src, head, 13) != 13 || head[0] != Magic[0] || head[1] != Magic[1] || head[2] != Magic[2] || head[3] != Magic[3] || head[4] != 1) throw new VaultAuthException("not a DeskPods vault file");
        var prefix = new byte[8]; Buffer.BlockCopy(head, 5, prefix, 0, 8);
        var lenB = new byte[4]; var ct = new byte[Chunk]; var tag = new byte[TagLen];
        using (var h = SHA256.Create())
        {
            for (uint i = 0; ; i++)
            {
                if (ReadFull(src, lenB, 4) != 4) throw new VaultAuthException("file is cut short");
                int n = BitConverter.ToInt32(lenB, 0);
                if (n < 0 || n > Chunk) throw new VaultAuthException("damaged data");
                if (ReadFull(src, ct, n) != n || ReadFull(src, tag, TagLen) != TagLen) throw new VaultAuthException("file is cut short");
                bool last = src.Position >= src.Length;
                var plain = Run(false, key, ChunkNonce(prefix, i), ct, n, ChunkAad(folderId, fileId, i, last), tag);
                h.TransformBlock(plain, 0, n, null, 0);
                if (dst != null) dst.Write(plain, 0, n);
                Wipe(plain);
                if (last) break;
            }
            h.TransformFinalBlock(new byte[0], 0, 0); return Hex(h.Hash);
        }
    }
    public static string HashFile(string path)
    {
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)) using (var h = SHA256.Create()) return Hex(h.ComputeHash(fs));
    }
}

// ---- Windows Hello: the master key is also encrypted to the user's own Windows Hello key (Microsoft Passport KSP, kept by the TPM / Hello container).
// Encrypting needs no prompt; decrypting shows the Windows Hello prompt (fingerprint / face / PIN). If Hello is reset or removed, the password still works.
static class VaultHello
{
    public static bool ForceUnavailable;   // selftest: the "this PC has no Windows Hello" path
    const string Ksp = "Microsoft Passport Key Storage Provider";
    const int PadPkcs1 = 2, Silent = 0x40;
    public const int UserCancelled = unchecked((int)0x80090036);
    [DllImport("ncrypt.dll", CharSet = CharSet.Unicode)] static extern int NCryptOpenStorageProvider(out IntPtr phProvider, string pszProviderName, int dwFlags);
    [DllImport("ncrypt.dll", CharSet = CharSet.Unicode)] static extern int NCryptOpenKey(IntPtr hProvider, out IntPtr phKey, string pszKeyName, int dwLegacyKeySpec, int dwFlags);
    [DllImport("ncrypt.dll", CharSet = CharSet.Unicode)] static extern int NCryptSetProperty(IntPtr hObject, string pszProperty, byte[] pbInput, int cbInput, int dwFlags);
    [DllImport("ncrypt.dll")] static extern int NCryptEncrypt(IntPtr hKey, byte[] pbInput, int cbInput, IntPtr pPaddingInfo, byte[] pbOutput, int cbOutput, out int pcbResult, int dwFlags);
    [DllImport("ncrypt.dll")] static extern int NCryptDecrypt(IntPtr hKey, byte[] pbInput, int cbInput, IntPtr pPaddingInfo, byte[] pbOutput, int cbOutput, out int pcbResult, int dwFlags);
    [DllImport("ncrypt.dll")] static extern int NCryptFreeObject(IntPtr hObject);
    [DllImport("cryptngc.dll", CharSet = CharSet.Unicode)] static extern int NgcGetDefaultDecryptionKeyName(string pszSid, int dwReserved1, int dwReserved2, out string ppszKeyName);
    static int checkedAt = -100000; static bool lastOk;
    // the user's default Windows Hello decryption key ("" = Hello is not set up / not supported on this PC)
    public static string KeyName()
    {
        if (ForceUnavailable) return "";
        try
        {
            string sid = WindowsIdentity.GetCurrent().User.Value, name;
            int hr = NgcGetDefaultDecryptionKeyName(sid, 0, 0, out name);
            return hr == 0 && !string.IsNullOrEmpty(name) ? name : "";
        }
        catch { return ""; }
    }
    public static bool Available()
    {
        if (ForceUnavailable) return false;
        if (Environment.TickCount - checkedAt < 15000) return lastOk;
        bool ok = false;
        try
        {
            if (KeyName().Length > 0) { IntPtr p; if (NCryptOpenStorageProvider(out p, Ksp, 0) == 0) { NCryptFreeObject(p); ok = true; } }
        }
        catch { ok = false; }
        lastOk = ok; checkedAt = Environment.TickCount; return ok;
    }
    static IntPtr OpenKey(string name, bool silent)
    {
        IntPtr prov, key;
        int st = NCryptOpenStorageProvider(out prov, Ksp, 0); if (st != 0) throw new CryptographicException("Windows Hello (0x" + st.ToString("X8") + ")");
        try { st = NCryptOpenKey(prov, out key, name, 0, silent ? Silent : 0); if (st != 0) throw new CryptographicException("Windows Hello key (0x" + st.ToString("X8") + ")"); }
        finally { NCryptFreeObject(prov); }
        return key;
    }
    // no prompt: uses the public half of the Hello key
    public static byte[] Wrap(string keyName, byte[] secret)
    {
        IntPtr key = OpenKey(keyName, true);
        try
        {
            int n; int st = NCryptEncrypt(key, secret, secret.Length, IntPtr.Zero, null, 0, out n, PadPkcs1); if (st != 0) throw new CryptographicException("Windows Hello encrypt (0x" + st.ToString("X8") + ")");
            var o = new byte[n]; st = NCryptEncrypt(key, secret, secret.Length, IntPtr.Zero, o, o.Length, out n, PadPkcs1); if (st != 0) throw new CryptographicException("Windows Hello encrypt (0x" + st.ToString("X8") + ")");
            if (n != o.Length) Array.Resize(ref o, n);
            return o;
        }
        finally { NCryptFreeObject(key); }
    }
    // shows the Windows Hello prompt over hwnd; returns null when the user cancels
    public static byte[] Unwrap(string keyName, byte[] wrapped, IntPtr hwnd, string message, out int status)
    {
        status = 0;
        IntPtr key = OpenKey(keyName, false);
        try
        {
            if (hwnd != IntPtr.Zero) { var hb = IntPtr.Size == 8 ? BitConverter.GetBytes(hwnd.ToInt64()) : BitConverter.GetBytes(hwnd.ToInt32()); NCryptSetProperty(key, "HWND Handle", hb, hb.Length, 0); }
            if (!string.IsNullOrEmpty(message)) { var mb = Encoding.Unicode.GetBytes(message + "\0"); NCryptSetProperty(key, "Use Context", mb, mb.Length, 0); }
            var one = BitConverter.GetBytes(1); NCryptSetProperty(key, "PinCacheIsGestureRequired", one, one.Length, 0);
            var o = new byte[Math.Max(64, wrapped.Length * 2)]; int n;
            status = NCryptDecrypt(key, wrapped, wrapped.Length, IntPtr.Zero, o, o.Length, out n, PadPkcs1);
            if (status != 0) return null;
            var r = new byte[n]; Buffer.BlockCopy(o, 0, r, 0, n); VaultCrypto.Wipe(o); return r;
        }
        finally { NCryptFreeObject(key); }
    }
}

static class LockedVault
{
    public static string Root = Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeskPods"), "vaults");
    public static string TempRoot = Path.Combine(Path.GetTempPath(), "DeskPods_vault");
    public const string Prefix = "dpvault:";
    public const string LockGlyph = "\uE72E";
    public static int IdleMinutes = 5;
    public const int MinPassword = 6;
    public static int OpenGraceSeconds = 60;   // a just-opened temporary copy is never deleted before its program had time to open it
    static readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    static readonly UTF8Encoding U8 = new UTF8Encoding(false);

    class Opened { public string Folder, Entry, Path, Sha; public DateTime At; }
    class Session
    {
        public string Id; public byte[] Key; public VaultIndex Index;
        public List<AppCfg> Apps = new List<AppCfg>();
        public Dictionary<AppCfg, VaultEntry> Map = new Dictionary<AppCfg, VaultEntry>();
        public DateTime Touched = DateTime.Now;
    }
    static readonly Dictionary<string, Session> sessions = new Dictionary<string, Session>();
    // temporary plain copies of opened files; the key of their folder is kept (only) until each copy is synced back and removed
    static readonly List<Opened> opened = new List<Opened>();
    static readonly Dictionary<string, byte[]> pendingKeys = new Dictionary<string, byte[]>();
    public static event Action<string> AutoLock;   // the idle timeout fired for this folder (the host closes its window)

    public static string Dir(string id) { var v = LockedDesk.VaultDirOf(id); return v ?? Path.Combine(Root, id); }   // v0.11.1: inside its Desktop folder once moved there
    static string HeaderPath(string id) { return Path.Combine(Dir(id), "vault.json"); }
    static string IndexPath(string id) { return Path.Combine(Dir(id), "index.dpv"); }
    static string FilesDir(string id) { return Path.Combine(Dir(id), "files"); }
    public static string BlobPath(string id, string entryId) { return Path.Combine(FilesDir(id), entryId + ".dpv"); }
    static string AadPw(string id) { return "DeskPods/pw/v1|" + id; }
    static string AadIndex(string id) { return "DeskPods/index/v1|" + id; }
    public static bool IsVaultPath(string p) { return p != null && p.StartsWith(Prefix, StringComparison.Ordinal); }
    public static bool Exists(string id) { return !string.IsNullOrEmpty(id) && File.Exists(HeaderPath(id)); }
    public static bool IsUnlocked(string id) { lock (sessions) return id != null && sessions.ContainsKey(id); }
    public static bool HasFiles(string id) { try { var d = FilesDir(id); return Directory.Exists(d) && Directory.GetFiles(d, "*.dpv").Length > 0; } catch { return true; } }
    public static VaultHeader Header(string id) { return js.Deserialize<VaultHeader>(File.ReadAllText(HeaderPath(id), Encoding.UTF8)); }
    static void WriteAtomic(string path, byte[] data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tmp = path + ".tmp";
        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) { fs.Write(data, 0, data.Length); fs.Flush(true); }
        if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
    }
    static void WriteHeader(string id, VaultHeader h) { WriteAtomic(HeaderPath(id), U8.GetBytes(js.Serialize(h))); }
    static Session Get(string id) { lock (sessions) { Session s; return id != null && sessions.TryGetValue(id, out s) ? s : null; } }

    // ---- folder cfg glue (Store.Load / SaveJson): a locked cfg holds the decrypted list only while it is unlocked, and it is never written to the json
    public static void Attach(FolderCfg c)
    {
        if (c == null || !c.locked) return;
        c.dir = "";
        var s = Get(c.id); c.apps = s != null ? s.Apps : new List<AppCfg>();
    }
    public static bool OwnsList(FolderCfg c) { var s = c == null ? null : Get(c.id); return s != null && ReferenceEquals(c.apps, s.Apps); }

    // ---- create / unlock / lock
    public static void Create(string id, string password)
    {
        if (string.IsNullOrEmpty(id)) throw new ArgumentException("id");
        if (password == null || password.Length < MinPassword) throw new ArgumentException("password");
        if (Exists(id)) throw new InvalidOperationException("vault exists");
        Directory.CreateDirectory(FilesDir(id));
        var master = VaultCrypto.Random(VaultCrypto.KeyLen);
        var h = new VaultHeader(); var salt = VaultCrypto.Random(VaultCrypto.SaltLen); h.iter = VaultCrypto.DefaultIter; h.salt = Convert.ToBase64String(salt);
        var kek = VaultCrypto.Pbkdf2(password, salt, h.iter);
        try { h.pwWrap = Convert.ToBase64String(VaultCrypto.Seal(kek, master, AadPw(id))); } finally { VaultCrypto.Wipe(kek); }
        WriteHeader(id, h);
        var s = new Session { Id = id, Key = master, Index = new VaultIndex() };
        SaveIndex(s);
        lock (sessions) sessions[id] = s;
    }
    static byte[] KeyFromPassword(string id, string password)
    {
        var h = Header(id);
        var kek = VaultCrypto.Pbkdf2(password, Convert.FromBase64String(h.salt), h.iter);
        try { return VaultCrypto.Open(kek, Convert.FromBase64String(h.pwWrap), AadPw(id)); }
        finally { VaultCrypto.Wipe(kek); }
    }
    public static bool CheckPassword(string id, string password) { try { var k = KeyFromPassword(id, password); VaultCrypto.Wipe(k); return true; } catch (VaultAuthException) { return false; } }
    public static bool Unlock(string id, string password)
    {
        if (IsUnlocked(id)) return CheckPassword(id, password);
        byte[] key;
        try { key = KeyFromPassword(id, password); } catch (VaultAuthException) { return false; }
        Open(id, key); return true;
    }
    static void Open(string id, byte[] key)
    {
        var plain = VaultCrypto.Open(key, File.ReadAllBytes(IndexPath(id)), AadIndex(id));
        var idx = js.Deserialize<VaultIndex>(U8.GetString(plain)) ?? new VaultIndex(); VaultCrypto.Wipe(plain);
        if (idx.items == null) idx.items = new List<VaultEntry>();
        var s = new Session { Id = id, Key = key, Index = idx };
        foreach (var e in idx.items) { var a = ToApp(e); s.Apps.Add(a); s.Map[a] = e; }
        lock (sessions) sessions[id] = s;
        try { SyncLeftovers(s); } catch (Exception ex) { Crash.Log("vault leftovers", ex); }
    }
    static AppCfg ToApp(VaultEntry e) { return new AppCfg { name = e.name, path = e.kind == "file" ? Prefix + e.id : e.path, icon = e.icon, uses = e.uses }; }
    public static void Lock(string id)
    {
        Session s; lock (sessions) { if (!sessions.TryGetValue(id, out s)) return; sessions.Remove(id); }
        bool keep;
        lock (opened) keep = opened.Any(o => o.Folder == id);
        if (keep) lock (pendingKeys) pendingKeys[id] = s.Key;   // copies still open in other programs: synced back by Sweep, then the key goes too
        Sweep(false);
        if (!keep) VaultCrypto.Wipe(s.Key);
        s.Apps.Clear(); s.Map.Clear(); s.Index = null;
        lock (iconMem) iconMem.Clear();
    }
    public static void LockAll() { List<string> ids; lock (sessions) ids = sessions.Keys.ToList(); foreach (var id in ids) Lock(id); }
    public static void Touch(string id) { var s = Get(id); if (s != null) s.Touched = DateTime.Now; }
    public static string HelloKeyFor(string id) { try { var h = Header(id); return string.IsNullOrEmpty(h.helloWrap) ? "" : (h.helloKey ?? ""); } catch { return ""; } }
    public static bool HelloOn(string id) { return HelloKeyFor(id).Length > 0; }

    // ---- Windows Hello
    public static bool HelloEnable(string id, string password, out string err)
    {
        err = null;
        string kn = VaultHello.KeyName(); if (kn.Length == 0 || !VaultHello.Available()) { err = "unavailable"; return false; }
        byte[] key = null; var s = Get(id);
        try
        {
            if (s != null) key = s.Key; else { try { key = KeyFromPassword(id, password); } catch (VaultAuthException) { err = "password"; return false; } }
            var h = Header(id); h.helloKey = kn; h.helloWrap = Convert.ToBase64String(VaultHello.Wrap(kn, key)); WriteHeader(id, h);
            return true;
        }
        catch (Exception ex) { err = ex.Message; return false; }
        finally { if (s == null) VaultCrypto.Wipe(key); }
    }
    public static void HelloDisable(string id) { var h = Header(id); h.helloKey = ""; h.helloWrap = ""; WriteHeader(id, h); }
    // shows the Windows Hello prompt; false + err ("cancel" / "changed" / message) when it did not unlock
    public static bool UnlockWithHello(string id, IntPtr hwnd, string message, out string err)
    {
        err = null;
        if (IsUnlocked(id)) return true;
        var h = Header(id);
        if (string.IsNullOrEmpty(h.helloWrap) || !VaultHello.Available()) { err = "unavailable"; return false; }
        int st; byte[] key;
        try { key = VaultHello.Unwrap(h.helloKey, Convert.FromBase64String(h.helloWrap), hwnd, message, out st); }
        catch (Exception ex) { err = ex.Message; return false; }
        if (key == null) { err = st == VaultHello.UserCancelled || st == unchecked((int)0x800704C7) ? "cancel" : "changed"; return false; }
        try { Open(id, key); return true; }
        catch (VaultAuthException) { VaultCrypto.Wipe(key); err = "changed"; return false; }
    }

    // ---- password change: only the 32-byte master key is re-wrapped (new salt); Windows Hello keeps working
    public static bool ChangePassword(string id, string oldPw, string newPw)
    {
        if (newPw == null || newPw.Length < MinPassword) throw new ArgumentException("password");
        byte[] key; try { key = KeyFromPassword(id, oldPw); } catch (VaultAuthException) { return false; }
        try
        {
            var h = Header(id); var salt = VaultCrypto.Random(VaultCrypto.SaltLen); h.salt = Convert.ToBase64String(salt); h.iter = VaultCrypto.DefaultIter;
            var kek = VaultCrypto.Pbkdf2(newPw, salt, h.iter);
            try { h.pwWrap = Convert.ToBase64String(VaultCrypto.Seal(kek, key, AadPw(id))); } finally { VaultCrypto.Wipe(kek); }
            WriteHeader(id, h); return true;
        }
        finally { VaultCrypto.Wipe(key); }
    }

    // ---- index
    static void SaveIndex(Session s)
    {
        var items = new List<VaultEntry>();
        foreach (var a in s.Apps)
        {
            VaultEntry e;
            if (!s.Map.TryGetValue(a, out e))
            {   // an item added by older code paths: a reference only (never a file it does not own)
                e = new VaultEntry { id = VaultCrypto.NewId(), kind = "ref", path = a.path };
                s.Map[a] = e;
            }
            e.name = a.name; e.icon = a.icon; e.uses = a.uses;
            if (e.kind == "ref") e.path = a.path;
            items.Add(e);
        }
        if (s.Index != null)
        {   // an encrypted file is never dropped from the index by accident: whatever is missing from the list comes back at the end
            foreach (var e in s.Index.items) if (e.kind == "file" && !items.Contains(e)) { items.Add(e); var a = ToApp(e); s.Apps.Add(a); s.Map[a] = e; }
        }
        else s.Index = new VaultIndex();
        s.Index.items = items;
        var plain = U8.GetBytes(js.Serialize(s.Index));
        try { WriteAtomic(IndexPath(s.Id), VaultCrypto.Seal(s.Key, plain, AadIndex(s.Id))); } finally { VaultCrypto.Wipe(plain); }
    }
    public static void SaveIfOwned(FolderCfg c) { var s = c == null ? null : Get(c.id); if (s != null && ReferenceEquals(c.apps, s.Apps)) SaveIndex(s); }
    public static VaultEntry EntryOf(string id, AppCfg a) { var s = Get(id); VaultEntry e; return s != null && a != null && s.Map.TryGetValue(a, out e) ? e : null; }

    // ---- what goes in: files are encrypted into the vault (the original is removed only after the encrypted copy decrypts to the same SHA-256);
    // programs and anything in Windows / Program Files / ProgramData / the Start menu stay where they are (a hidden reference), folders are refused
    public static bool KeepInPlace(string p)
    {
        string ext = (Path.GetExtension(p) ?? "").ToLowerInvariant();
        if (ext == ".exe" || ext == ".dll" || ext == ".sys" || ext == ".msi" || ext == ".com" || ext == ".scr" || ext == ".cpl") return true;
        foreach (var sf in new[] { Environment.SpecialFolder.Windows, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.CommonApplicationData,
            Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.CommonStartMenu })
        {
            string d; try { d = Environment.GetFolderPath(sf); } catch { continue; }
            if (!string.IsNullOrEmpty(d) && p.StartsWith(d.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }
    public static bool SyncForTest;   // selftest: Items.AddPaths encrypts right away
    public static List<AppCfg> AddPaths(FolderCfg f, IEnumerable<string> paths, out int skipped, out int kept)
    {
        skipped = 0; kept = 0; var added = new List<AppCfg>();
        var s = Get(f.id); if (s == null) { skipped = paths.Count(); return added; }
        foreach (var p in paths)
        {
            try
            {
                if (Directory.Exists(p) || !File.Exists(p)) { skipped++; continue; }
                if (s.Apps.Any(x => string.Equals(x.path, p, StringComparison.OrdinalIgnoreCase))) continue;
                string ext = (Path.GetExtension(p) ?? "").ToLowerInvariant();
                if (ext == ".lnk") { var tg = Store.LnkTarget(p); if (tg != null && string.Equals(tg, Store.Exe, StringComparison.OrdinalIgnoreCase)) { skipped++; continue; } }
                int k; var a = AddOne(s, p, null, null, out k); kept += k;
                if (a != null) added.Add(a); else skipped++;
            }
            catch (Exception ex) { skipped++; Crash.Log("vault add", ex); }
        }
        if (added.Count > 0) SaveIndex(s);
        return added;
    }
    static AppCfg AddOne(Session s, string p, string name, string icon, out int kept)
    {
        kept = 0;
        string ext = (Path.GetExtension(p) ?? "").ToLowerInvariant();
        string nm = name ?? ((ext == ".lnk" || ext == ".url") ? Path.GetFileNameWithoutExtension(p) : Path.GetFileName(p));
        string png = IconPng(p);
        if (KeepInPlace(p))
        {
            var r = new VaultEntry { id = VaultCrypto.NewId(), kind = "ref", path = p, name = nm, png = png, icon = icon };
            var ar = ToApp(r); s.Apps.Add(ar); s.Map[ar] = r; s.Index.items.Add(r); kept = 1; return ar;
        }
        var e = new VaultEntry { id = VaultCrypto.NewId(), kind = "file", file = Path.GetFileName(p), name = nm, png = png, icon = icon };
        string blob = BlobPath(s.Id, e.id), tmp = blob + ".tmp";
        Directory.CreateDirectory(FilesDir(s.Id));
        string sha; long size;
        using (var src = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var dst = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) { VaultCrypto.EncryptStream(s.Key, s.Id, e.id, src, dst, out sha, out size); dst.Flush(true); }
        string back; using (var fs = new FileStream(tmp, FileMode.Open, FileAccess.Read, FileShare.Read)) back = VaultCrypto.DecryptStream(s.Key, s.Id, e.id, fs, null);
        string again = VaultCrypto.HashFile(p);   // the source did not change while it was being encrypted
        if (back != sha || again != sha) { try { File.Delete(tmp); } catch { } throw new IOException("verify failed: " + p); }
        File.Move(tmp, blob);
        e.sha = sha; e.size = size;
        var a = ToApp(e); s.Apps.Add(a); s.Map[a] = e; s.Index.items.Add(e);
        SaveIndex(s);   // the index knows the file before the original goes away
        try { File.SetAttributes(p, FileAttributes.Normal); File.Delete(p); Native.Notify(0x4, p); }
        catch (Exception ex) { Crash.Note("[locked] encrypted but the original could not be removed (in use?): " + ex.Message); }
        return a;
    }
    // ---- big files without freezing the UI: Prepare (any thread) encrypts + verifies into files\<id>.dpv, Commit (UI thread) adds them to the index
    // and removes each original only if it did not change since it was encrypted. A folder locked in between: the prepared files are thrown away.
    public static List<VaultPrep> Prepare(string folderId, IList<string> paths, Action<int, int> progress)
    {
        var res = new List<VaultPrep>(); var s = Get(folderId); if (s == null || !Exists(folderId)) return res;   // no vault (being removed): nothing is written, nothing deleted
        byte[] key = (byte[])s.Key.Clone();
        bool low = LowPrio.Begin();   // v0.12.3: big files are streamed 1 MB at a time at background CPU / disk priority, so the PC stays responsive
        try
        {
            int i = 0;
            foreach (var p in paths)
            {
                i++; if (progress != null) { try { progress(i, paths.Count); } catch { } }
                var pr = new VaultPrep { Path = p }; res.Add(pr);
                try
                {
                    if (Directory.Exists(p) || !File.Exists(p)) { pr.Skip = true; continue; }
                    string ext = (Path.GetExtension(p) ?? "").ToLowerInvariant();
                    pr.Name = (ext == ".lnk" || ext == ".url") ? Path.GetFileNameWithoutExtension(p) : Path.GetFileName(p);
                    if (KeepInPlace(p)) { pr.Ref = true; continue; }
                    var e = new VaultEntry { id = VaultCrypto.NewId(), kind = "file", file = Path.GetFileName(p), name = pr.Name };
                    var fi = new FileInfo(p); pr.SrcSize = fi.Length; pr.SrcTime = fi.LastWriteTimeUtc;
                    string blob = BlobPath(folderId, e.id), tmp = blob + ".tmp"; Directory.CreateDirectory(FilesDir(folderId));
                    string sha; long size;
                    using (var src = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan))
                    using (var dst = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20, FileOptions.SequentialScan)) { VaultCrypto.EncryptStream(key, folderId, e.id, src, dst, out sha, out size); dst.Flush(true); }
                    string back; using (var fs = new FileStream(tmp, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan)) back = VaultCrypto.DecryptStream(key, folderId, e.id, fs, null);
                    if (back != sha || size != pr.SrcSize) { File.Delete(tmp); pr.Skip = true; continue; }
                    File.Move(tmp, blob); e.sha = sha; e.size = size; pr.Entry = e;
                }
                catch (Exception ex) { pr.Skip = true; Crash.Log("vault prepare", ex); }
            }
        }
        finally { VaultCrypto.Wipe(key); if (low) LowPrio.End(); }
        return res;
    }
    public static List<AppCfg> Commit(FolderCfg f, List<VaultPrep> preps, out int skipped)
    {
        skipped = 0; var added = new List<AppCfg>(); var s = Get(f.id);
        foreach (var pr in preps)
        {
            bool ok = false;
            try
            {
                if (s == null || pr.Skip || !Exists(f.id)) continue;
                if (s.Apps.Any(x => string.Equals(x.path, pr.Path, StringComparison.OrdinalIgnoreCase))) { ok = true; continue; }
                if (pr.Ref)
                {
                    var r = new VaultEntry { id = VaultCrypto.NewId(), kind = "ref", path = pr.Path, name = pr.Name, png = IconPng(pr.Path) };
                    var ar = ToApp(r); s.Apps.Add(ar); s.Map[ar] = r; s.Index.items.Add(r); added.Add(ar); ok = true; continue;
                }
                var fi = new FileInfo(pr.Path);
                if (!fi.Exists || fi.Length != pr.SrcSize || fi.LastWriteTimeUtc != pr.SrcTime) continue;   // changed meanwhile: not taken
                pr.Entry.png = IconPng(pr.Path);
                var a = ToApp(pr.Entry); s.Apps.Add(a); s.Map[a] = pr.Entry; s.Index.items.Add(pr.Entry);
                SaveIndex(s);
                try { File.SetAttributes(pr.Path, FileAttributes.Normal); File.Delete(pr.Path); Native.Notify(0x4, pr.Path); } catch (Exception ex) { Crash.Note("[locked] encrypted but the original could not be removed: " + ex.Message); }
                added.Add(a); ok = true;
            }
            catch (Exception ex) { Crash.Log("vault commit", ex); }
            finally
            {
                if (!ok) { skipped++; if (pr.Entry != null && (s == null || !s.Index.items.Contains(pr.Entry))) { try { File.Delete(BlobPath(f.id, pr.Entry.id)); } catch { } } }
            }
        }
        if (s != null && added.Count > 0) SaveIndex(s);
        return added;
    }
    // an item dragged in from another DeskPods folder
    public static bool Adopt(FolderCfg f, AppCfg it)
    {
        var s = Get(f.id); if (s == null || it == null || string.IsNullOrEmpty(it.path) || IsVaultPath(it.path)) return false;
        if (!File.Exists(it.path)) return false;
        if (s.Apps.Any(x => string.Equals(x.path, it.path, StringComparison.OrdinalIgnoreCase))) return false;
        int kept; var a = AddOne(s, it.path, it.name, it.icon, out kept); if (a == null) return false;
        SaveIndex(s); return true;
    }
    static string IconPng(string p)
    {
        try
        {
            var b = Native.GetIcon(p, 128); if (b == null) return null;
            var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(b));
            using (var ms = new MemoryStream()) { enc.Save(ms); return Convert.ToBase64String(ms.ToArray()); }
        }
        catch { return null; }
    }
    static readonly Dictionary<string, BitmapSource> iconMem = new Dictionary<string, BitmapSource>();
    public static BitmapSource IconFor(AppCfg a)
    {
        foreach (var s in AllSessions())
        {
            VaultEntry e; if (!s.Map.TryGetValue(a, out e) || string.IsNullOrEmpty(e.png)) continue;
            lock (iconMem)
            {
                BitmapSource b; if (iconMem.TryGetValue(e.id, out b)) return b;
                try { var bmp = new BitmapImage(); bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.StreamSource = new MemoryStream(Convert.FromBase64String(e.png)); bmp.EndInit(); bmp.Freeze(); iconMem[e.id] = bmp; return bmp; }
                catch { return null; }
            }
        }
        return null;
    }
    static List<Session> AllSessions() { lock (sessions) return sessions.Values.ToList(); }

    // ---- open: decrypt to %TEMP%\DeskPods_vault\<folder>\<item>\<name>; synced back + removed when the folder locks (see Sweep)
    public static string Materialize(string id, AppCfg a)
    {
        var s = Get(id); VaultEntry e; if (s == null || !s.Map.TryGetValue(a, out e) || e.kind != "file") return null;
        string dir = Path.Combine(Path.Combine(TempRoot, id), e.id); Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, string.IsNullOrEmpty(e.file) ? e.name : e.file);
        lock (opened) { var cur = opened.FirstOrDefault(o => o.Path == path); if (cur != null && File.Exists(path)) { cur.At = DateTime.Now; return path; } }
        string sha;
        using (var src = new FileStream(BlobPath(id, e.id), FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var dst = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read)) sha = VaultCrypto.DecryptStream(s.Key, id, e.id, src, dst);
        lock (opened) { opened.RemoveAll(o => o.Path == path); opened.Add(new Opened { Folder = id, Entry = e.id, Path = path, Sha = sha, At = DateTime.Now }); }
        return path;
    }
    static bool InUse(string p) { try { using (new FileStream(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return false; } catch (FileNotFoundException) { return false; } catch (DirectoryNotFoundException) { return false; } catch { return true; } }
    static byte[] KeyOf(string id) { var s = Get(id); if (s != null) return s.Key; lock (pendingKeys) { byte[] k; return pendingKeys.TryGetValue(id, out k) ? k : null; } }
    // re-encrypt a changed temporary copy over its vault file (verified first)
    static void Reseal(string id, byte[] key, string entryId, string path, out string sha)
    {
        string blob = BlobPath(id, entryId), tmp = blob + ".tmp"; long size;
        using (var src = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var dst = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) { VaultCrypto.EncryptStream(key, id, entryId, src, dst, out sha, out size); dst.Flush(true); }
        string back; using (var fs = new FileStream(tmp, FileMode.Open, FileAccess.Read, FileShare.Read)) back = VaultCrypto.DecryptStream(key, id, entryId, fs, null);
        if (back != sha) { File.Delete(tmp); throw new IOException("verify failed"); }
        File.Replace(tmp, blob, null);
        var s = Get(id);
        if (s != null) { var e = s.Index.items.FirstOrDefault(x => x.id == entryId); if (e != null) { e.sha = sha; e.size = size; SaveIndex(s); } }
        else
        {   // locked meanwhile: update the index with the pending key
            var plain = VaultCrypto.Open(key, File.ReadAllBytes(IndexPath(id)), AadIndex(id));
            var idx = js.Deserialize<VaultIndex>(U8.GetString(plain)); VaultCrypto.Wipe(plain);
            var e = idx.items.FirstOrDefault(x => x.id == entryId); if (e != null) { e.sha = sha; e.size = size; }
            var np = U8.GetBytes(js.Serialize(idx)); WriteAtomic(IndexPath(id), VaultCrypto.Seal(key, np, AadIndex(id))); VaultCrypto.Wipe(np);
        }
    }
    // final = app exit (no grace period). A copy that another program still holds open is kept and tried again later.
    public static int Sweep(bool final)
    {
        List<Opened> list; lock (opened) list = opened.ToList();
        foreach (var o in list)
        {
            if (IsUnlocked(o.Folder) && !final) continue;   // still in use by the open folder
            if ((DateTime.Now - o.At).TotalSeconds < OpenGraceSeconds) continue;   // its program may still be opening it (even at exit: synced at the next unlock)
            try
            {
                if (File.Exists(o.Path))
                {
                    if (InUse(o.Path)) continue;
                    var key = KeyOf(o.Folder); if (key == null) continue;
                    if (VaultCrypto.HashFile(o.Path) != o.Sha) { string sha; Reseal(o.Folder, key, o.Entry, o.Path, out sha); }
                    File.SetAttributes(o.Path, FileAttributes.Normal); File.Delete(o.Path);
                }
                try { var d = Path.GetDirectoryName(o.Path); if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); } catch { }
                try { var d2 = Path.Combine(TempRoot, o.Folder); if (Directory.Exists(d2) && Directory.GetFileSystemEntries(d2).Length == 0) Directory.Delete(d2); } catch { }
                lock (opened) opened.Remove(o);
            }
            catch (Exception ex) { Crash.Log("vault sweep", ex); }
        }
        lock (opened) lock (pendingKeys)
        {
            foreach (var id in pendingKeys.Keys.ToList()) if (!opened.Any(o => o.Folder == id)) { if (!IsUnlocked(id)) VaultCrypto.Wipe(pendingKeys[id]); pendingKeys.Remove(id); }
            return opened.Count;
        }
    }
    // copies left behind by a crash / power loss: synced back (if they were changed) the next time the folder is unlocked, then removed
    static void SyncLeftovers(Session s)
    {
        string d = Path.Combine(TempRoot, s.Id); if (!Directory.Exists(d)) return;
        foreach (var sub in Directory.GetDirectories(d))
        {
            string eid = Path.GetFileName(sub);
            lock (opened) if (opened.Any(o => o.Folder == s.Id && o.Entry == eid)) continue;
            var e = s.Index.items.FirstOrDefault(x => x.id == eid && x.kind == "file"); if (e == null) continue;
            foreach (var f in Directory.GetFiles(sub))
            {
                if (InUse(f)) { lock (opened) opened.Add(new Opened { Folder = s.Id, Entry = eid, Path = f, Sha = e.sha, At = DateTime.Now }); continue; }
                string sha; if (VaultCrypto.HashFile(f) != e.sha) Reseal(s.Id, s.Key, eid, f, out sha);
                File.SetAttributes(f, FileAttributes.Normal); File.Delete(f);
            }
            try { if (Directory.GetFileSystemEntries(sub).Length == 0) Directory.Delete(sub); } catch { }
        }
    }

    // ---- take one file back out (decrypted, verified) into dir; returns the new path, the item leaves the vault
    public static string Extract(string id, AppCfg a, string destDir)
    {
        var s = Get(id); VaultEntry e; if (s == null || !s.Map.TryGetValue(a, out e)) return null;
        if (e.kind != "file") { s.Apps.Remove(a); s.Map.Remove(a); s.Index.items.Remove(e); SaveIndex(s); return e.path; }
        lock (opened) { var o = opened.FirstOrDefault(x => x.Folder == id && x.Entry == e.id); if (o != null && File.Exists(o.Path)) { if (InUse(o.Path)) throw new IOException("in use"); string sh; if (VaultCrypto.HashFile(o.Path) != o.Sha) Reseal(id, s.Key, e.id, o.Path, out sh); File.Delete(o.Path); opened.Remove(o); } }
        Directory.CreateDirectory(destDir);
        string dest = Store.UniquePath(destDir, string.IsNullOrEmpty(e.file) ? e.name : e.file), tmp = dest + ".dpv_part";
        string sha;
        using (var src = new FileStream(BlobPath(id, e.id), FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var dst = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) { sha = VaultCrypto.DecryptStream(s.Key, id, e.id, src, dst); dst.Flush(true); }
        if (sha != e.sha || VaultCrypto.HashFile(tmp) != e.sha) { File.Delete(tmp); throw new IOException("verify failed"); }
        File.Move(tmp, dest);
        s.Apps.Remove(a); s.Map.Remove(a); s.Index.items.Remove(e); SaveIndex(s);
        try { File.Delete(BlobPath(id, e.id)); } catch { }
        return dest;
    }
    // delete one encrypted item for good (the caller asked the user first)
    public static void DeleteItem(string id, AppCfg a)
    {
        var s = Get(id); VaultEntry e; if (s == null || !s.Map.TryGetValue(a, out e)) return;
        lock (opened) foreach (var o in opened.Where(x => x.Folder == id && x.Entry == e.id).ToList()) { try { if (!InUse(o.Path)) File.Delete(o.Path); } catch { } opened.Remove(o); }
        s.Apps.Remove(a); s.Map.Remove(a); s.Index.items.Remove(e); SaveIndex(s);
        try { if (e.kind == "file") File.Delete(BlobPath(id, e.id)); } catch { }
    }
    // remove the lock: every file is decrypted (and verified) into destDir, programs keep their place; the vault is deleted only when all of it worked.
    // returns the items with their new paths, in the folder's order (null on a wrong password)
    public static List<AppCfg> Unvault(string id, string password, string destDir, out List<string> failed)
    {
        failed = new List<string>();
        bool wasOpen = IsUnlocked(id);
        if (!wasOpen && !Unlock(id, password)) return null;
        if (wasOpen && !CheckPassword(id, password)) return null;
        var s = Get(id);
        var result = new List<AppCfg>();
        foreach (var a in s.Apps.ToList())
        {
            try { string nm = a.name, ic = a.icon; int us = a.uses; var p = Extract(id, a, destDir); if (p != null) result.Add(new AppCfg { name = nm, path = p, icon = ic, uses = us }); }
            catch (Exception ex) { failed.Add(a.name + ": " + ex.Message); }
        }
        if (failed.Count == 0)
        {
            Lock(id);
            try { Directory.Delete(Dir(id), true); } catch (Exception ex) { Crash.Log("vault delete", ex); }
        }
        return result;
    }
    public static void DeleteVault(string id) { Lock(id); if (HasFiles(id)) return; try { if (Directory.Exists(Dir(id))) Directory.Delete(Dir(id), true); } catch { } }

    // ---- idle timeout + Windows session lock + app exit
    static DispatcherTimer timer;
    public static void Install(Dispatcher d)
    {
        if (timer != null) return;
        timer = new DispatcherTimer(DispatcherPriority.Background, d) { Interval = TimeSpan.FromSeconds(20) };
        timer.Tick += (s, e) =>
        {
            foreach (var se in AllSessions())
                if ((DateTime.Now - se.Touched).TotalMinutes >= IdleMinutes) { var h = AutoLock; if (h != null) { try { h(se.Id); } catch { } } if (IsUnlocked(se.Id)) Lock(se.Id); }
            try { Sweep(false); } catch { }
        };
        timer.Start();
        try { Microsoft.Win32.SystemEvents.SessionSwitch += (s, e) => { if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock) d.BeginInvoke(new Action(() => { foreach (var se in AllSessions()) { var h = AutoLock; if (h != null) { try { h(se.Id); } catch { } } } LockAll(); })); }; } catch { }
    }
    public static void Shutdown() { try { LockAll(); Sweep(true); } catch { } }
}

// background ("low") CPU and disk priority for the current worker thread; never used on a UI thread
static class LowPrio
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool SetThreadPriority(IntPtr h, int p);
    public static bool Begin()
    {
        if (System.Windows.Threading.Dispatcher.FromThread(System.Threading.Thread.CurrentThread) != null) return false;
        try { return SetThreadPriority(GetCurrentThread(), 0x00010000); } catch { return false; }   // THREAD_MODE_BACKGROUND_BEGIN
    }
    public static void End() { try { SetThreadPriority(GetCurrentThread(), 0x00020000); } catch { } }
}
