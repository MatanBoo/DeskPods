using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// v0.14.0 --v014shots <outdir> [lang]: the calendar's holiday choices + my days, the version picker and a new widget's store page,
// drawn off-screen in the DeskPods window with a throwaway setup and made-up data (nothing personal, nothing goes online).
static class V014Shots
{
    static void Pump(int ms)
    {
        var end = DateTime.UtcNow.AddMilliseconds(ms);
        while (DateTime.UtcNow < end) { var f = new System.Windows.Threading.DispatcherFrame(); System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => f.Continue = false)); System.Windows.Threading.Dispatcher.PushFrame(f); System.Threading.Thread.Sleep(15); }
    }
    public static string DemoReleases()
    {
        var rel = new[] { new[] { "v0.14.6-beta", "2026-12-24T12:00:00Z", "false" }, new[] { "v0.14.5-beta", "2026-12-22T16:00:00Z", "false" }, new[] { "v0.14.4-beta", "2026-12-22T12:00:00Z", "false" }, new[] { "v0.14.3-beta", "2026-12-16T13:00:00Z", "false" }, new[] { "v0.13.7-beta", "2026-12-15T17:56:17Z", "false" }, new[] { "v0.10.0-beta", "2026-12-14T18:17:05Z", "false" }, new[] { "v0.9.5-beta", "2026-12-12T14:11:42Z", "false" },
            new[] { "v0.9.4-beta", "2026-12-12T11:12:22Z", "true" }, new[] { "v0.9.3-beta", "2026-12-12T10:53:14Z", "true" }, new[] { "v0.9.2-beta", "2026-12-12T09:35:46Z", "true" }, new[] { "v0.9.1-beta", "2026-12-12T09:12:35Z", "true" }, new[] { "v0.9.0-beta", "2026-12-11T21:08:05Z", "true" } };
        var parts = rel.Select(r => "{\"tag_name\":\"" + r[0] + "\",\"draft\":false,\"prerelease\":" + r[2] + ",\"published_at\":\"" + r[1] + "\",\"html_url\":\"https://github.com/MatanBoo/DeskPods/releases/tag/" + r[0] + "\",\"body\":\"\",\"assets\":[{\"name\":\"DeskPods-" + r[0] + ".zip\",\"size\":1000000,\"digest\":\"sha256:" + new string('a', 64) + "\",\"browser_download_url\":\"https://github.com/MatanBoo/DeskPods/releases/download/" + r[0] + "/DeskPods-" + r[0] + ".zip\"}]}");
        return "[" + string.Join(",", parts) + "]";
    }
    static void Save(FrameworkElement fe, string file, double scale)
    {
        fe.UpdateLayout(); double w = Math.Ceiling(fe.ActualWidth), h = Math.Ceiling(fe.ActualHeight);
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen()) { dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x24)), null, new Rect(0, 0, w, h)); if (fe.FlowDirection == FlowDirection.RightToLeft) dc.PushTransform(new MatrixTransform(-1, 0, 0, 1, w, 0));   // a VisualBrush of a right-to-left element comes out mirrored: flip it back
            dc.DrawRectangle(new VisualBrush(fe) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, w, h)); }
        var rtb = new RenderTargetBitmap((int)(w * scale), (int)(h * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32); rtb.Render(dv);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(file)) enc.Save(fs);
    }
    static FrameworkElement Find(DependencyObject d, Func<FrameworkElement, bool> ok)
    {
        var fe = d as FrameworkElement; if (fe != null && ok(fe)) return fe;
        int n = 0; try { n = VisualTreeHelper.GetChildrenCount(d); } catch { }
        for (int i = 0; i < n; i++) { var r = Find(VisualTreeHelper.GetChild(d, i), ok); if (r != null) return r; }
        return null;
    }
    public static int Cli(string[] a)
    {
        string outDir = a.Length > 1 ? a[1] : Path.Combine(Path.GetTempPath(), "dp-v014shots"); Directory.CreateDirectory(outDir);
        string lang = a.Length > 2 ? a[2] : "he";
        string work = Path.Combine(Path.GetTempPath(), "dp-v014shots-work-" + lang); Directory.CreateDirectory(work);
        var log = new List<string>(); int made = 0;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += (s, e) =>
        {
            ManagerWindow mw = null;
            try
            {
                L.Apply(lang);
                WidgetStore.PathOverride = Path.Combine(work, "widgets.json"); try { File.Delete(WidgetStore.PathOverride); } catch { }
                CommunityStore.DirOverride = Path.Combine(work, "community"); StoreMedia.DirOverride = Path.Combine(work, "media"); StarCache.PathOverride = Path.Combine(work, "stars.json");
                OfficialInfo.ShotDirOverride = Path.Combine(work, "shots"); VersionList.TestJson = DemoReleases;
                DeskCard.NoPlace = true;
                WidgetStore.Update(c =>
                {
                    c.calendar.added = true; c.calendar.on = false; c.calendar.holidays = "jewish,christian,islamic,intl,mine";   // screenshots only: every holiday group on c.communityWarnSkip = true;
                    c.calendar.myDays = new List<MyDay> { new MyDay { name = "Dana's birthday", month = 12, day = 22, yearly = true }, new MyDay { name = "Trip to the north", month = 12, day = 29, yearly = false, year = DateTime.Today.Year } };
                    c.ping.added = true;
                });
                mw = new ManagerWindow(true); mw.ShowActivated = false; mw.Width = 1180; mw.Height = 900; mw.Left = -30000; mw.Top = 0; mw.Show(); mw.Left = -30000;
                mw.OpenWidget("calendar"); Pump(900);
                var cal = Find(mw, f => (f.Tag as string) == "widget-page:calendar");
                if (cal != null) { Save(cal, Path.Combine(outDir, lang + "-calendar-settings.png"), 1); made++; log.Add("shot calendar-settings"); } else log.Add("FAIL calendar page not found");
                mw.OpenWidget("store:ping"); Pump(1500);
                var det = Find(mw, f => (f.Tag as string) == "store-details:ping");
                if (det != null) { Save(det, Path.Combine(outDir, lang + "-store-new-widget-badge.png"), 1); made++; log.Add("shot store details"); } else log.Add("FAIL store details not found");
                mw.OpenSettingsForAudit(); Pump(700); mw.LoadVersionsNowForTest(); Pump(500);
                var vh = mw.VersionHostForTest; FrameworkElement card = vh;
                while (card != null && !(card is Border && ((Border)card).CornerRadius.TopLeft >= 17)) card = VisualTreeHelper.GetParent(card) as FrameworkElement;
                if (card != null) { Save(card, Path.Combine(outDir, lang + "-version-picker.png"), 1); made++; log.Add("shot version picker"); } else log.Add("FAIL version card not found");
            }
            catch (Exception ex) { log.Add("FAIL " + ex); }
            finally { try { if (mw != null) mw.Close(); } catch { } VersionList.TestJson = null; File.WriteAllLines(Path.Combine(outDir, lang + "-v014shots.log"), log); app.Shutdown(made == 3 ? 0 : 1); }
        };
        return app.Run();
    }
}
