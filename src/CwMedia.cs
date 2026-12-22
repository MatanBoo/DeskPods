using System.Collections.Generic;

public class CwMedia { public string Type = "image", Url = "", Poster = "", Caption = ""; public Dictionary<string, string> Captions = new Dictionary<string, string>(); public string Here() { string v; try { if (Captions != null && Captions.TryGetValue(L.Code, out v) && !string.IsNullOrEmpty(v)) return v; } catch {} return Caption; } }
