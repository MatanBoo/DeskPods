using System;
using System.Text;

// v0.13: running as the Microsoft Store (MSIX) package? The Store build shows only the official widgets (no Community column,
// no community widgets), so everything in it is ours and checked.
public static class Pkg
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int GetCurrentPackageFullName(ref int length, StringBuilder name);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int GetCurrentPackageFamilyName(ref int length, StringBuilder name);
    public static bool? ForceForTest;
    public static string TestFamilyName;   // selftest: "" = no family name, null = ask Windows, otherwise the name to use
    public static string FamilyName()
    {
        if (TestFamilyName != null) return TestFamilyName.Length == 0 ? null : TestFamilyName;
        if (!IsPackaged) return null;
        try
        {
            int len = 0;
            GetCurrentPackageFamilyName(ref len, null);
            if (len <= 1 || len > 1024) return null;
            var sb = new StringBuilder(len);
            if (GetCurrentPackageFamilyName(ref len, sb) != 0) return null;
            string n = sb.ToString();
            return string.IsNullOrEmpty(n) ? null : n;
        }
        catch { return null; }
    }
    static bool? cached;
    public static bool IsPackaged
    {
        get
        {
            if (ForceForTest.HasValue) return ForceForTest.Value;
            if (cached.HasValue) return cached.Value;
            bool r = false;
            try { int len = 0; int rc = GetCurrentPackageFullName(ref len, null); r = rc != 15700; }   // 15700 = APPMODEL_ERROR_NO_PACKAGE; Windows 7 / no API: not packaged
            catch { r = false; }
            cached = r; return r;
        }
    }
    public static bool CommunityAllowed { get { return !IsPackaged; } }
}
