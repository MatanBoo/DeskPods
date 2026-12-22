using System.Collections.Generic;

public class AppSearchHit
{
    public string Scope = "";
    public string Id = "";
    public string Title = "";
    public string Badge = "";
    public string Sub = "";
    public string Desc = "";
    public string Section = "";
    public int Tab = -1;
    public int Band; // 0 = the name matched, 1 = only the description or other text matched
    public List<string> Fields = new List<string>();
    public List<string> NameFields = new List<string>();
    public List<string> OtherFields = new List<string>();
}

