using System;
using System.Collections.Generic;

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

public class VaultPrep { public string Path, Name; public VaultEntry Entry; public bool Ref, Skip; public long SrcSize; public DateTime SrcTime; }

public class VaultIndex { public int v { get; set; } public List<VaultEntry> items { get; set; } public VaultIndex() { v = 1; items = new List<VaultEntry>(); } }

public class VaultAuthException : Exception { public VaultAuthException() : base("wrong password or damaged data") { } public VaultAuthException(string m) : base(m) { } }
