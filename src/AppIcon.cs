using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

// DeskPods icon: deskpods.ico beside the exe (and embedded in the exe via /win32icon); every path falls back gracefully
public static class AppIcon
{
    static string ExePath { get { try { return Process.GetCurrentProcess().MainModule.FileName; } catch { return Store.Exe; } } }
    static string IcoFile { get { return System.IO.Path.Combine(Store.Dir, "deskpods.ico"); } }
    // classic icon for the tray (small-icon size)
    public static System.Drawing.Icon Tray()
    {
        try { if (File.Exists(IcoFile)) return new System.Drawing.Icon(IcoFile, System.Windows.Forms.SystemInformation.SmallIconSize); } catch { }
        try { var i = System.Drawing.Icon.ExtractAssociatedIcon(ExePath); if (i != null) return i; } catch { }
        return System.Drawing.SystemIcons.Application;
    }
    // true when the real DeskPods icon (file or embedded in the exe) can be loaded
    public static bool HasReal
    {
        get
        {
            try { if (File.Exists(IcoFile)) { using (var i = new System.Drawing.Icon(IcoFile)) { if (i.Width > 0) return true; } } } catch { }
            try { using (var i = System.Drawing.Icon.ExtractAssociatedIcon(ExePath)) { return i != null && i.Width > 0; } } catch { }
            return false;
        }
    }
    // WPF window icon (title bar, taskbar, Alt+Tab): the multi-size .ico, else the exe's embedded icon
    public static System.Windows.Media.ImageSource Wpf()
    {
        try
        {
            if (File.Exists(IcoFile))
            {
                var d = new BitmapDecoder_Holder().Decode(IcoFile);
                if (d != null) return d;
            }
        }
        catch { }
        try
        {
            using (var ic = System.Drawing.Icon.ExtractAssociatedIcon(ExePath))
            {
                var bs = Imaging.CreateBitmapSourceFromHIcon(ic.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                bs.Freeze(); return bs;
            }
        }
        catch { }
        return null;
    }
    class BitmapDecoder_Holder
    {
        public System.Windows.Media.ImageSource Decode(string path)
        {
            var dec = BitmapDecoder.Create(new Uri(path), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            if (dec.Frames.Count == 0) return null;
            BitmapFrame best = dec.Frames[0];
            foreach (var f in dec.Frames) if (f.PixelWidth > best.PixelWidth) best = f;   // WPF downsamples; the largest frame keeps Alt+Tab sharp
            best.Freeze(); return best;
        }
    }
}