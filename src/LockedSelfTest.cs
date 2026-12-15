using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

// v0.11 locked folders: crypto known-answer tests, vault round trips, wrong password, tamper detection, change password, remove lock,
// the "no Windows Hello" path and the glue (json never holds the items, settings, texts). Dummy files in a temp folder only.
static class LockedSelfTest
{
    static string Hex(byte[] b) { return VaultCrypto.Hex(b); }
    static byte[] FromHex(string h) { var b = new byte[h.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(h.Substring(i * 2, 2), 16); return b; }
    static bool Throws(Action a) { try { a(); return false; } catch (Exception) { return true; } }
    static string Blob(string id, AppCfg a) { var e = LockedVault.EntryOf(id, a); return e == null ? null : LockedVault.BlobPath(id, e.id); }
    static void Flip(string path, long at) { var b = File.ReadAllBytes(path); b[(int)Math.Min(at, b.Length - 1)] ^= 0x5A; File.WriteAllBytes(path, b); }

    static string AttachAnd(FolderCfg f, string id) { LockedVault.Attach(f); return LockedVault.Materialize(id, f.apps.First(a => a.name == "big.bin")); }
    public static void Run(Action<string, bool> chk, string tmp)
    {
        LockedDeskTest.Run(chk, tmp);   // v0.11.1: the real Desktop folder + drops
        string oldRoot = LockedVault.Root, oldTemp = LockedVault.TempRoot; int oldGrace = LockedVault.OpenGraceSeconds; bool oldForce = VaultHello.ForceUnavailable;
        string root = Path.Combine(tmp, "lk_vaults"), troot = Path.Combine(tmp, "lk_temp"), src = Path.Combine(tmp, "lk_src"), outd = Path.Combine(tmp, "lk_out");
        try
        {
            LockedVault.Root = root; LockedVault.TempRoot = troot; LockedVault.OpenGraceSeconds = 0;
            foreach (var d in new[] { root, troot, src, outd }) Directory.CreateDirectory(d);

            // ---- known answers (RFC 6070-style PBKDF2-HMAC-SHA256, NIST GCM test case 13)
            chk("locked: PBKDF2-HMAC-SHA256 matches the published test vector",
                Hex(VaultCrypto.Pbkdf2("passwd", Encoding.UTF8.GetBytes("salt"), 1)).StartsWith("55ac046e56e3089fec1691c22544b605f94185216dde0465e68b9d57c20dacbc"));
            var tag = new byte[16]; var ct = VaultCrypto.EncryptRaw(new byte[32], new byte[12], new byte[16], new byte[0], tag);
            chk("locked: AES-256-GCM matches the NIST test vector (cipher text + tag)", Hex(ct) == "cea7403d4d606b6e074ec5d3baf39d18" && Hex(tag) == "d0d1c8a799996bf0265b98b5d48ab919");
            var k1 = VaultCrypto.Random(32); var sealedB = VaultCrypto.Seal(k1, Encoding.UTF8.GetBytes("hello vault"), "aad1");
            chk("locked: seal / open round trip", Encoding.UTF8.GetString(VaultCrypto.Open(k1, sealedB, "aad1")) == "hello vault");
            var bad = (byte[])sealedB.Clone(); bad[bad.Length - 20] ^= 1;
            chk("locked: a changed byte, a wrong key or a wrong label is refused", Throws(() => VaultCrypto.Open(k1, bad, "aad1")) && Throws(() => VaultCrypto.Open(VaultCrypto.Random(32), sealedB, "aad1")) && Throws(() => VaultCrypto.Open(k1, sealedB, "aad2")));

            // ---- dummy files
            string fTxt = Path.Combine(src, "notes.txt"), fEmpty = Path.Combine(src, "empty.dat"), fBig = Path.Combine(src, "big.bin"), fExe = Path.Combine(src, "tool.exe");
            File.WriteAllText(fTxt, "secret dummy text 12345", Encoding.UTF8); File.WriteAllBytes(fEmpty, new byte[0]);
            var big = VaultCrypto.Random(2621440 + 123); File.WriteAllBytes(fBig, big); File.WriteAllBytes(fExe, new byte[] { 0x4D, 0x5A, 0, 0 });
            string hTxt = VaultCrypto.HashFile(fTxt), hEmpty = VaultCrypto.HashFile(fEmpty), hBig = VaultCrypto.HashFile(fBig);

            const string id = "lk_selftest", pw = "dummy-pass-1", pw2 = "dummy-pass-2";
            LockedVault.Create(id, pw);
            var f = new FolderCfg { id = id, name = "Locked test", locked = true, apps = new List<AppCfg>() };
            LockedVault.Attach(f);
            chk("locked: a new vault is open after creation and the folder uses its list", LockedVault.Exists(id) && LockedVault.IsUnlocked(id) && LockedVault.OwnsList(f));
            chk("locked: a password shorter than 6 characters is refused", Throws(() => LockedVault.Create("lk_short", "12345")));

            // background path (Prepare on another thread + Commit) for the big + text file, the direct path for the rest
            int progressCalls = 0;
            var preps = System.Threading.Tasks.Task.Factory.StartNew(() => LockedVault.Prepare(id, new List<string> { fBig, fTxt }, (i, n) => progressCalls++)).Result;
            int sk; var added = LockedVault.Commit(f, preps, out sk);
            int sk2, kept; var added2 = LockedVault.AddPaths(f, new[] { fEmpty, fExe, src }, out sk2, out kept);
            chk("locked: files are encrypted on a background thread with progress, then added", added.Count == 2 && sk == 0 && progressCalls == 2);
            chk("locked: the direct path adds files, keeps programs in place and refuses folders", added2.Count == 2 && kept == 1 && sk2 == 1);
            chk("locked: originals are removed only after the encrypted copy was verified; programs stay", !File.Exists(fTxt) && !File.Exists(fBig) && !File.Exists(fEmpty) && File.Exists(fExe));
            chk("locked: the folder shows 4 items", f.apps.Count == 4);
            var aTxt = f.apps.First(a => a.name == "notes.txt"); var aBig = f.apps.First(a => a.name == "big.bin"); var aEmpty = f.apps.First(a => a.name == "empty.dat");
            var blobTxt = File.ReadAllBytes(Blob(id, aTxt));
            chk("locked: the vault file holds no readable text", Encoding.UTF8.GetString(blobTxt).IndexOf("secret dummy", StringComparison.Ordinal) < 0 && File.ReadAllText(Path.Combine(LockedVault.Dir(id), "index.dpv"), Encoding.UTF8).IndexOf("notes.txt", StringComparison.Ordinal) < 0);
            chk("locked: the big file is split into several encrypted chunks", new FileInfo(Blob(id, aBig)).Length > big.Length + 3 * 16);
            chk("locked: the folder's json never contains its items", Store.JsonFor(f).IndexOf("notes.txt", StringComparison.Ordinal) < 0 && f.apps.Count == 4);

            // ---- lock / wrong password / unlock
            LockedVault.Lock(id); LockedVault.Attach(f);
            chk("locked: after locking, the items are gone from memory", !LockedVault.IsUnlocked(id) && f.apps.Count == 0);
            chk("locked: a wrong password does not open it", !LockedVault.Unlock(id, "wrong-password") && !LockedVault.IsUnlocked(id) && !LockedVault.CheckPassword(id, "wrong-password"));
            chk("locked: the right password opens it", LockedVault.Unlock(id, pw) && LockedVault.IsUnlocked(id));
            LockedVault.Attach(f);
            aTxt = f.apps.FirstOrDefault(a => a.name == "notes.txt"); aBig = f.apps.FirstOrDefault(a => a.name == "big.bin"); aEmpty = f.apps.FirstOrDefault(a => a.name == "empty.dat");
            chk("locked: all 4 items come back after unlocking", f.apps.Count == 4 && aTxt != null && aBig != null && aEmpty != null && f.apps.Any(a => a.path == fExe));
            string pTxt = LockedVault.Materialize(id, aTxt), pBig = LockedVault.Materialize(id, aBig), pEmpty = LockedVault.Materialize(id, aEmpty);
            chk("locked: opening an item decrypts the exact same content (text, empty, 2.5 MB)", VaultCrypto.HashFile(pTxt) == hTxt && VaultCrypto.HashFile(pBig) == hBig && VaultCrypto.HashFile(pEmpty) == hEmpty && pTxt.StartsWith(troot));

            // ---- an edit in the temporary copy is saved back; the copy is removed after locking
            File.WriteAllText(pTxt, "edited dummy text", Encoding.UTF8);
            LockedVault.Lock(id); LockedVault.Sweep(false);
            chk("locked: temporary copies are cleaned up after locking", !File.Exists(pTxt) && !File.Exists(pBig) && !File.Exists(pEmpty));
            LockedVault.Unlock(id, pw); LockedVault.Attach(f); aTxt = f.apps.First(a => a.name == "notes.txt");
            var pTxt2 = LockedVault.Materialize(id, aTxt);
            chk("locked: a change made while it was open is encrypted back into the vault", File.ReadAllText(pTxt2, Encoding.UTF8) == "edited dummy text");
            LockedVault.Lock(id); LockedVault.Sweep(false); LockedVault.Unlock(id, pw); LockedVault.Attach(f);
            aTxt = f.apps.First(a => a.name == "notes.txt"); aBig = f.apps.First(a => a.name == "big.bin");

            // ---- tamper detection
            string bTxt = Blob(id, aTxt), bBig = Blob(id, aBig), save = Path.Combine(tmp, "lk_save.bin"), saveBig = Path.Combine(tmp, "lk_saveb.bin");
            File.Copy(bTxt, save, true); File.Copy(bBig, saveBig, true);
            Flip(bTxt, new FileInfo(bTxt).Length - 5);
            chk("locked: a changed vault file is detected (not opened)", Throws(() => LockedVault.Materialize(id, aTxt)));
            File.Copy(save, bTxt, true);
            using (var fs = new FileStream(bBig, FileMode.Open, FileAccess.Write)) fs.SetLength(fs.Length - (fs.Length - (1 << 20)) / 2);
            chk("locked: a cut-off vault file is detected", Throws(() => LockedVault.Materialize(id, aBig)));
            File.Copy(save, bBig, true);
            chk("locked: swapping two vault files is detected", Throws(() => LockedVault.Materialize(id, aBig)));
            File.Copy(saveBig, bBig, true);
            chk("locked: after restoring, both open again", VaultCrypto.HashFile(LockedVault.Materialize(id, aBig)) == hBig && File.ReadAllText(LockedVault.Materialize(id, aTxt), Encoding.UTF8) == "edited dummy text");
            LockedVault.Lock(id); LockedVault.Sweep(false);
            string idx = Path.Combine(LockedVault.Dir(id), "index.dpv"), hdr = Path.Combine(LockedVault.Dir(id), "vault.json"), saveIdx = Path.Combine(tmp, "lk_idx.bin"), saveHdr = Path.Combine(tmp, "lk_hdr.json");
            File.Copy(idx, saveIdx, true); File.Copy(hdr, saveHdr, true);
            Flip(idx, 30);
            bool idxBad; try { idxBad = !LockedVault.Unlock(id, pw); } catch (Exception) { idxBad = true; }
            chk("locked: a changed item list is detected", idxBad && !LockedVault.IsUnlocked(id));
            File.Copy(saveIdx, idx, true);
            var hj = File.ReadAllText(hdr, Encoding.UTF8); var js = new JavaScriptSerializer(); var hh = js.Deserialize<VaultHeader>(hj); var wrap = Convert.FromBase64String(hh.pwWrap); wrap[wrap.Length - 1] ^= 1; hh.pwWrap = Convert.ToBase64String(wrap); File.WriteAllText(hdr, js.Serialize(hh), Encoding.UTF8);
            bool hdrBad; try { hdrBad = !LockedVault.Unlock(id, pw); } catch (Exception) { hdrBad = true; }
            chk("locked: a changed password record is detected", hdrBad && !LockedVault.IsUnlocked(id));
            File.Copy(saveHdr, hdr, true);
            chk("locked: after restoring, the password opens it again", LockedVault.Unlock(id, pw));

            // ---- change password
            chk("locked: changing the password needs the current one", !LockedVault.ChangePassword(id, "wrong-password", pw2));
            chk("locked: change password: the new one works, the old one doesn't", LockedVault.ChangePassword(id, pw, pw2) && !LockedVault.CheckPassword(id, pw) && LockedVault.CheckPassword(id, pw2));
            LockedVault.Lock(id);
            chk("locked: after changing the password, the files still open", LockedVault.Unlock(id, pw2) && VaultCrypto.HashFile(AttachAnd(f, id)) == hBig);

            // ---- no Windows Hello on this PC: never offered, nothing breaks, the password still works
            LockedVault.Lock(id); LockedVault.Sweep(false);
            VaultHello.ForceUnavailable = true;
            string herr; bool en = LockedVault.HelloEnable(id, pw2, out herr); string uerr; bool uh = LockedVault.UnlockWithHello(id, IntPtr.Zero, "x", out uerr);
            chk("locked: without Windows Hello the option is hidden and can't be turned on", !VaultHello.Available() && !LockedUi.HelloOffered() && !en && !LockedVault.HelloOn(id) && !uh);
            VaultHello.ForceUnavailable = oldForce;
            bool realHello = false; try { realHello = VaultHello.Available(); } catch { }
            chk("INFO locked: Windows Hello on this PC: " + (realHello ? "available (unlock with it needs the owner present)" : "not set up"), true);
            chk("locked: the password still opens it after the no-Hello path", LockedVault.Unlock(id, pw2));
            if (realHello)
            {   // turning Hello on only uses the public half of the Hello key: no prompt. Unlocking with it shows the Hello prompt, so it is not run here.
                string e2; bool on = LockedVault.HelloEnable(id, pw2, out e2);
                chk("locked: Windows Hello can be turned on for a folder (no prompt) and off again" + (on ? "" : " (" + e2 + ")"), on && LockedVault.HelloOn(id) && LockedVault.CheckPassword(id, pw2));
                LockedVault.HelloDisable(id);
                chk("locked: after turning Hello off, the folder is password-only again", !LockedVault.HelloOn(id));
            }

            // ---- remove lock: every file back, verified, the vault removed
            List<string> failed;
            chk("locked: remove lock with a wrong password does nothing", LockedVault.Unvault(id, "wrong-password", outd, out failed) == null && LockedVault.Exists(id));
            LockedVault.Lock(id); LockedVault.Sweep(false);
            var back = LockedVault.Unvault(id, pw2, outd, out failed);
            var bTxtOut = back == null ? null : back.FirstOrDefault(a => a.name == "notes.txt"); var bBigOut = back == null ? null : back.FirstOrDefault(a => a.name == "big.bin");
            chk("locked: remove lock decrypts every file back (verified) and deletes the vault", back != null && failed.Count == 0 && back.Count == 4 && bTxtOut != null && File.ReadAllText(bTxtOut.path, Encoding.UTF8) == "edited dummy text"
                && bBigOut != null && VaultCrypto.HashFile(bBigOut.path) == hBig && back.Any(a => a.path == fExe) && !LockedVault.Exists(id) && !Directory.Exists(LockedVault.Dir(id)));

            // ---- glue
            chk("locked: programs and Windows files stay where they are", LockedVault.KeepInPlace(@"C:\Windows\notepad.exe") && LockedVault.KeepInPlace(fExe) && !LockedVault.KeepInPlace(Path.Combine(src, "x.docx")));
            var stg = new Settings { lockWarnSkip = true };
            chk("locked: 'Don't show again' is saved in settings and survives a visual reset", Fx.ResetVisual(stg).lockWarnSkip && new JavaScriptSerializer().Serialize(stg).Contains("\"lockWarnSkip\":true"));
            var tr = (Dictionary<string, string[]>)typeof(L).GetField("Tr", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            var missing = LockedLang.KeysForTest.Where(k => { string[] v; return !tr.TryGetValue(k, out v) || v == null || v.Length != 8 || v.Any(string.IsNullOrEmpty); }).ToList();
            chk("locked: every locked-folder text exists in all 9 languages" + (missing.Count > 0 ? " (missing: " + missing[0] + ")" : ""), missing.Count == 0 && tr.ContainsKey(LockedUi.WarnTitle) && tr.ContainsKey(LockedUi.WarnText));
        }
        catch (Exception ex) { chk("locked: unexpected error " + ex, false); }
        finally
        {
            try { LockedVault.LockAll(); LockedVault.Sweep(true); } catch { }
            LockedVault.Root = oldRoot; LockedVault.TempRoot = oldTemp; LockedVault.OpenGraceSeconds = oldGrace; VaultHello.ForceUnavailable = oldForce;
            foreach (var d in new[] { root, troot, src, outd }) { try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch { } }
            foreach (var n in new[] { "lk_save.bin", "lk_saveb.bin", "lk_idx.bin", "lk_hdr.json" }) { try { File.Delete(Path.Combine(tmp, n)); } catch { } }
        }
    }

    // DeskPods.exe --locktest <outdir>: only these tests, results in <outdir>\locktest.txt; returns the number of failures
    public static int Cli(string[] a)
    {
        string outDir = a.Length > 1 ? a[1] : Path.GetTempPath();
        string tmp = Path.Combine(Path.GetTempPath(), "DeskPods_locktest_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(tmp); Directory.CreateDirectory(outDir);
        var log = new List<string>(); int fails = 0, n = 0;
        Action<string, bool> chk = (name, ok) => { if (name.StartsWith("INFO")) { log.Add(name); return; } n++; if (!ok) fails++; log.Add((ok ? "PASS " : "FAIL ") + name); };
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try { Run(chk, tmp); } catch (Exception ex) { fails++; log.Add("FAIL crash " + ex); }
        try { Directory.Delete(tmp, true); } catch { }
        log.Add(string.Format("{0} checks, {1} failed, {2:0.0}s", n, fails, sw.Elapsed.TotalSeconds));
        File.WriteAllLines(Path.Combine(outDir, "locktest.txt"), log, Encoding.UTF8);
        return fails;
    }
}
