using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;

// Glide settings.txt writer and the run/stop rule. Lives in the core so a self-test can
// check the file without starting Glide, and so a missing module DLL cannot skip a restore.
static class GlideConfig
{
    public static string SettingsDirOverride;

    public static string SettingsDir
    {
        get
        {
            if (!string.IsNullOrEmpty(SettingsDirOverride)) return SettingsDirOverride;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Glide");
        }
    }
    public static string SettingsPath { get { return Path.Combine(SettingsDir, "settings.txt"); } }

    public static bool ShouldRun(bool moduleActive, bool toggleOn, bool hostRunning, bool gameModeActive)
    {
        return moduleActive && toggleOn && hostRunning && !gameModeActive;
    }

    public static int ClampMaterial(int v) { if (v < 0) return 0; if (v > 3) return 3; return v; }
    public static int ClampSize(int v)
    {
        if (v <= 0) return 100;
        if (v < 50) return 50;
        if (v > 300) return 300;
        return v;
    }

    public static string WriteSettings(int material, int size)
    {
        material = ClampMaterial(material);
        size = ClampSize(size);
        var map = ReadMap();
        map["on"] = "1";
        map["material"] = material.ToString();
        map["size"] = size.ToString();
        map["updates"] = "0";
        var sb = new StringBuilder();
        foreach (var kv in map) sb.Append(kv.Key).Append(' ').Append(kv.Value).Append('\n');
        string text = sb.ToString();
        Directory.CreateDirectory(SettingsDir);
        string dest = SettingsPath;
        string tmp = dest + ".new";
        File.WriteAllText(tmp, text, new UTF8Encoding(false));
        if (File.Exists(dest)) File.Replace(tmp, dest, null); else File.Move(tmp, dest);
        return text;
    }

    static Dictionary<string, string> ReadMap()
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        string[] keys = {
            "on", "feel", "material", "size", "stretch", "tail", "clicks", "shake", "sound", "mic",
            "caps", "lang", "copied", "focus", "bend", "scroll", "updates", "share", "strength",
            "breathe", "video", "look", "typing", "contrast", "dot"
        };
        string[] defaults = {
            "1", "1", "0", "100", "1", "1", "1", "1", "0", "1",
            "1", "1", "1", "25", "1", "1", "0", "0", "100",
            "1", "1", "0", "1", "0", "0"
        };
        for (int i = 0; i < keys.Length; i++) map[keys[i]] = defaults[i];
        try
        {
            if (!File.Exists(SettingsPath)) return map;
            foreach (var raw in File.ReadAllLines(SettingsPath))
            {
                string line = (raw ?? "").Trim();
                int sp = line.IndexOf(' ');
                if (sp <= 0) continue;
                string name = line.Substring(0, sp);
                string val = line.Substring(sp + 1).Trim();
                if (map.ContainsKey(name) && val.Length > 0) map[name] = val;
            }
        }
        catch { }
        map["updates"] = "0";
        return map;
    }

    public static bool HasGlideAutostart()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                return k != null && k.GetValue("Glide") != null;
        }
        catch { return false; }
    }
}
