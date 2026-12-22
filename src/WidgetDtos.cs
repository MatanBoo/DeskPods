using System;
using System.Globalization;

public class AlertSource
{
    public string Code, Kind, Url, Url2, Agency, NameEn, NameHe;
    public int PollSec;
    public string PlaceName()
    {
        if (Code == "GLOBAL") return L.T("כל העולם");
        if (L.Code == "he" && !string.IsNullOrEmpty(NameHe)) return NameHe;
        try { return new RegionInfo(Code).DisplayName; } catch { return NameEn ?? Code; }
    }
    public string AgencyName()
    {
        if (L.Code == "he" && Code == "IL") return "פיקוד העורף";
        return Agency ?? "";
    }
    public string Line() { return PlaceName() + " · " + AgencyName(); }
}

public class RadioStation { public string Name = "", Url = "", Country = "", Codec = ""; public int Bitrate; }

public class CookPreset { public string Name = ""; public int Min; public bool BuiltIn; }

public class GeoHit { public string Name, Admin, Country, Code; public double Lat, Lon; public override string ToString() { return Name + (string.IsNullOrEmpty(Admin) ? "" : ", " + Admin) + (string.IsNullOrEmpty(Country) ? "" : ", " + Country); } }

public class City { public string Id, Tz; public string[] Names; public City(string id, string tz, string[] n) { Id = id; Tz = tz; Names = n; } }
