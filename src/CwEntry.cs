using System.Collections.Generic;

public class CwEntry
{
    public string Id = "", Name = "", Desc = "", Author = "", Version = "", Package = "", Sha = ""; public List<string> Network = new List<string>();
    public CwPackage Pkg; public byte[] Bytes; public string Problem = "", Loc = "", Catalog = "";
    public Dictionary<string, string> Names = new Dictionary<string, string>(), Descs = new Dictionary<string, string>();   // v0.13.4 translations from the catalog
    public string NameHere() { string v; try { if (Names != null && Names.TryGetValue(L.Code, out v) && !string.IsNullOrEmpty(v)) return v; } catch {} return Name; }
    public string DescHere() { string v; try { if (Descs != null && Descs.TryGetValue(L.Code, out v) && !string.IsNullOrEmpty(v)) return v; } catch {} return Desc; }
    public string Repo = ""; public bool Recommended, ByDeveloper, Verified;   // v0.13.1 GitHub repo (for stars) + curation badges (trusted only from the official catalog)
}
