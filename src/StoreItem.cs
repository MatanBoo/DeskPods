using System;

public class StoreItem
{
    public string Key = "", Name = "", Desc = "", Author = "", Github = "", Repo = "", Glyph = "", Logo = "", Host = "";
    public bool Official, Recommended, ByDeveloper, Verified, Added, On; public DateTime Updated = DateTime.MinValue; public CwEntry Entry;
}
