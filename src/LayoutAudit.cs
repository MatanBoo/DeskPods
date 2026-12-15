using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// v0.13.2 --layoutaudit <outdir>: every page of the DeskPods window in all 9 languages and two widths, drawn off-screen with a throwaway widget setup.
// Finds Hebrew text left in other languages, badges that are clipped or covered by a toggle, and clipped banner buttons; saves he / en screenshots.
partial class ManagerWindow
{
    public void SetStoreForAudit(string filter, string view, List<CwEntry> entries)
    {
        wcfg = WidgetStore.Update(c => { c.storeFilter = filter; c.storeView = view; c.communityWarnSkip = true; });
        if (entries != null) { communityOpen = true; communityList = entries; communityErr = null; }
        BuildMain();
    }
    public void ShowBannerForAudit() { updateBannerHost.Child = new InAppUpdateBanner(Updater.Current, Accent); updateBannerHost.Visibility = Visibility.Visible; }
}
static class LayoutAudit
{
    static readonly Regex HeRx = new Regex("[\u0590-\u05FF]");
    static void Pump(int ms)
    {
        var end = DateTime.UtcNow.AddMilliseconds(ms);
        while (DateTime.UtcNow < end) { var f = new System.Windows.Threading.DispatcherFrame(); System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => f.Continue = false)); System.Windows.Threading.Dispatcher.PushFrame(f); System.Threading.Thread.Sleep(15); }
    }
    static IEnumerable<DependencyObject> Walk(DependencyObject d)
    {
        yield return d; int n = 0; try { n = VisualTreeHelper.GetChildrenCount(d); } catch { }
        for (int i = 0; i < n; i++) foreach (var x in Walk(VisualTreeHelper.GetChild(d, i))) yield return x;
    }
    static string TagPath(DependencyObject d)
    {
        var p = d; while (p != null) { var fe = p as FrameworkElement; if (fe != null && fe.Tag is string && ((string)fe.Tag).Length > 0) return (string)fe.Tag; p = VisualTreeHelper.GetParent(p); }
        return "";
    }
    static IEnumerable<string> Texts(DependencyObject d)
    {
        var tb = d as TextBlock; if (tb != null && !string.IsNullOrEmpty(tb.Text)) yield return tb.Text;
        var fe = d as FrameworkElement; if (fe != null && fe.ToolTip is string) yield return (string)fe.ToolTip;
        var cc = d as ContentControl; if (cc != null && cc.Content is string) yield return (string)cc.Content;
        var tx = d as TextBox; if (tx != null && tx.Tag is string && ((string)tx.Tag).Length > 0 && !string.IsNullOrEmpty(tx.Text)) yield return tx.Text;
    }
    static bool Clipped(FrameworkElement e, FrameworkElement stop)
    {
        DependencyObject p = e;
        while (p != null && p != stop)
        {
            var u = p as UIElement; if (u != null && LayoutInformation.GetLayoutClip((FrameworkElement)(p as FrameworkElement ?? e)) != null) { var fe = p as FrameworkElement; if (fe != null && fe.DesiredSize.Width > fe.ActualWidth + 1.5) return true; }
            p = VisualTreeHelper.GetParent(p);
        }
        return false;
    }
    public static int Cli(string[] a)
    {
        string outDir = a.Length > 1 ? a[1] : Path.Combine(Path.GetTempPath(), "dp-layoutaudit"); Directory.CreateDirectory(outDir);
        string work = Path.Combine(Path.GetTempPath(), "dp-layoutaudit-work"); Directory.CreateDirectory(work);
        var log = new List<string>(); int problems = 0, shots = 0; var dump = new List<string>();
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += (s, e) =>
        {
            try
            {
                WidgetStore.PathOverride = Path.Combine(work, "widgets.json"); try { File.Delete(WidgetStore.PathOverride); } catch { }
                CommunityStore.DirOverride = Path.Combine(work, "community"); StoreMedia.DirOverride = Path.Combine(work, "media"); StarCache.PathOverride = Path.Combine(work, "stars.json");
                OfficialInfo.ShotDirOverride = Path.Combine(work, "shots");
                DeskCard.NoPlace = true;
                WidgetStore.Update(c => { foreach (var k in WidgetStore.Kinds) { var w = c.Get(k); w.added = true; w.on = k != "weather"; } c.communityWarnSkip = true; c.worldclock.cities = new List<string> { "tel-aviv", "new-york", "tokyo", "london" }; });
                var mine = new HashSet<string>(StringComparer.Ordinal);   // the user's own names (folders, apps) are not UI strings
                try { foreach (var f in Store.LoadAll()) { mine.Add(f.name ?? ""); foreach (var ap in f.apps ?? new List<AppCfg>()) mine.Add(ap.name ?? ""); } } catch { }
                var fake = new List<CwEntry>();
                for (int i = 0; i < 3; i++) fake.Add(new CwEntry { Id = "audit.long" + i, Name = i == 0 ? "A very very long community widget name that never ends at all" : i == 1 ? "Ultra-Mega-Superlong-Widget-Name-Without-Spaces-Whatsoever" : "Short", Desc = "Audit sample", Author = "audit", Version = "1.0.0", Recommended = true, ByDeveloper = true, Verified = true, Repo = "MatanBoo/DeskPods-Widgets" });
                var found = new SortedSet<string>();
                foreach (var lang in L.Codes)
                {
                    L.Apply("he"); var mw = new ManagerWindow(true); mw.ShowActivated = false; mw.Height = 860; mw.Left = -30000; mw.Top = 0; mw.Width = 1100; mw.Show(); mw.Left = -30000;
                    L.Apply(lang); mw.ApplyLang(); mw.ShowBannerForAudit();   // like switching the language while the window is open
                    foreach (int width in new[] { 1100, 1900 })
                    {
                        mw.Width = width; Pump(200);
                        var pages = new List<Tuple<string, Action>>();
                        pages.Add(Tuple.Create<string, Action>("mine", () => mw.OpenWidget("mine")));
                        pages.Add(Tuple.Create<string, Action>("store-grid", () => { mw.OpenWidget("store"); Pump(lang == L.Codes[0] && width == 1100 ? 6000 : 300); mw.SetStoreForAudit("all", "grid", fake); }));
                        pages.Add(Tuple.Create<string, Action>("store-list", () => { mw.OpenWidget("store"); mw.SetStoreForAudit("all", "list", fake); }));
                        if (width == 1100)
                        {
                            foreach (var k in WidgetStore.Kinds) { string kk = k; pages.Add(Tuple.Create<string, Action>("store:" + kk, () => mw.OpenWidget("store:" + kk))); pages.Add(Tuple.Create<string, Action>(kk, () => mw.OpenWidget(kk))); }
                            pages.Add(Tuple.Create<string, Action>("settings", () => mw.OpenSettingsForAudit()));
                            foreach (var cid in new[] { "matanboo.world-clocks", "matanboo.github-repo", "matanboo.crypto-trending" }) { string cc = cid; pages.Add(Tuple.Create<string, Action>("store:cw:" + cc, () => { mw.SetStoreForAudit("all", "grid", null); mw.OpenWidget("store:cw:" + cc); Pump(2500); })); }
                        }
                        foreach (var pg in pages)
                        {
                            try { pg.Item2(); } catch (Exception ex) { log.Add("PAGE FAIL " + lang + " " + pg.Item1 + " " + ex.Message); problems++; continue; }
                            Pump(250); mw.UpdateLayout(); var root = (FrameworkElement)mw.Content; root.UpdateLayout();
                            var all = Walk(root).ToList();
                            foreach (var d in all) { var fe0 = d as FrameworkElement; if (fe0 != null && !fe0.IsVisible && !(fe0.ToolTip is string)) continue; foreach (var t in Texts(d)) dump.Add(lang + "\t" + width + "\t" + pg.Item1 + "\t" + TagPath(d) + "\t" + t.Replace("\n", " ").Replace("\t", " ")); }
                            if (lang != "he")
                                foreach (var d in all) foreach (var t in Texts(d))
                                    {
                                        if (!HeRx.IsMatch(t) || mine.Contains(t) || mine.Any(m => m.Length > 1 && t.Contains(m))) continue;
                                        var fe = d as FrameworkElement; if (fe != null && !fe.IsVisible && !(fe.ToolTip is string)) continue;
                                        string tp = TagPath(d); if (tp.StartsWith("cal-")) continue;   // the Hebrew calendar dates are Hebrew on purpose
                                        found.Add(t.Replace("\n", " ") + "   [" + pg.Item1 + " / " + tp + "]");
                                    }
                            var toggles = all.OfType<FrameworkElement>().Where(x => "toggle".Equals(x.Tag) && x.IsVisible).Select(x => { try { return x.TransformToAncestor(root).TransformBounds(new Rect(0, 0, x.ActualWidth, x.ActualHeight)); } catch { return Rect.Empty; } }).ToList();
                            foreach (var b in all.OfType<FrameworkElement>().Where(x => x.Tag is string && ((string)x.Tag).StartsWith("badge:") && x.IsVisible))
                            {
                                Rect r; try { r = b.TransformToAncestor(root).TransformBounds(new Rect(0, 0, b.ActualWidth, b.ActualHeight)); } catch { continue; }
                                bool bad = b.ActualWidth < 6 || r.Left < -0.5 || r.Right > root.ActualWidth + 0.5 || toggles.Any(t => t.IntersectsWith(r) && Rect.Intersect(t, r).Width > 0.5 && Rect.Intersect(t, r).Height > 0.5) || Clipped(b, root);
                                if (bad) { problems++; log.Add("BADGE " + lang + " " + width + " " + pg.Item1 + " " + b.Tag + " at " + r); }
                            }
                            if (pg.Item1 == "mine" || pg.Item1 == "store-grid")
                            {   // every card: the name at the same height, the buttons at the same distance from the bottom, all cards equally tall
                                var cards = all.OfType<FrameworkElement>().Where(x => x.Tag is string && (((string)x.Tag).StartsWith("mine-item:") || ((string)x.Tag).StartsWith("store-item:")) && x.IsVisible).ToList();
                                var nameY = new List<double>(); var btnB = new List<double>(); var hs = new List<double>();
                                foreach (var cd in cards)
                                {
                                    hs.Add(cd.ActualHeight);
                                    var nr = Walk(cd).OfType<FrameworkElement>().FirstOrDefault(x => "name-row".Equals(x.Tag)); if (nr != null) nameY.Add(nr.TransformToAncestor(cd).Transform(new Point(0, 0)).Y);
                                    var b1 = Walk(cd).OfType<Button>().FirstOrDefault(); if (b1 != null) btnB.Add(cd.ActualHeight - b1.TransformToAncestor(cd).Transform(new Point(0, b1.ActualHeight)).Y);
                                }
                                Func<List<double>, bool> same = l => l.Count == 0 || l.Max() - l.Min() <= 1.5;
                                if (!same(nameY) || !same(hs) || !same(btnB)) { problems++; log.Add("ALIGN " + lang + " " + width + " " + pg.Item1 + " nameY " + string.Join(",", nameY.Select(v => v.ToString("0")).Distinct()) + " h " + string.Join(",", hs.Select(v => v.ToString("0")).Distinct()) + " btn " + string.Join(",", btnB.Select(v => v.ToString("0")).Distinct())); }
                            }
                            foreach (var bt in all.OfType<Button>().Where(x => x.IsVisible && x.ActualWidth > 0))
                                if (bt.DesiredSize.Width > bt.ActualWidth + 1.5 && LayoutInformation.GetLayoutClip(bt) != null) { problems++; log.Add("CLIP " + lang + " " + width + " " + pg.Item1 + " button '" + bt.Content + "'"); }
                            if ((lang == "he" || lang == "en") && (pg.Item1 == "mine" || pg.Item1.StartsWith("store-") || (width == 1100 && (pg.Item1 == "worldclock" || pg.Item1 == "settings" || pg.Item1 == "store:worldclock"))))
                            {
                                Save(root, Path.Combine(outDir, lang + "-" + width + "-" + pg.Item1.Replace(":", "_") + ".png")); shots++;
                                if (pg.Item1 == "worldclock")
                                {
                                    var sv = all.OfType<ScrollViewer>().OrderByDescending(x => x.ScrollableHeight).FirstOrDefault();
                                    if (sv != null) { sv.ScrollToEnd(); Pump(300); root.UpdateLayout(); Save(root, Path.Combine(outDir, lang + "-" + width + "-worldclock-cities.png")); shots++; }
                                    var tb = all.OfType<TextBox>().FirstOrDefault(x => "wc-search".Equals(x.Tag));
                                    if (tb != null) { tb.Text = lang == "he" ? "לונ" : "lon"; Pump(300); root.UpdateLayout(); Save(root, Path.Combine(outDir, lang + "-" + width + "-worldclock-search.png")); shots++; tb.Text = ""; }
                                }
                            }
                        }
                    }
                    try { mw.Close(); } catch { }
                }
                foreach (var f in found) { log.Add("HEBREW " + f); problems++; }
                // the Recycle Bin inside a folder: a real shortcut in a throwaway folder, drawn with the icon a folder shows
                try
                {
                    L.Apply("en"); string fd = Path.Combine(work, "binfolder"); Directory.CreateDirectory(fd);
                    foreach (var old in Directory.GetFiles(fd, "*.lnk")) { if (RecycleBin.IsShortcut(old)) File.Delete(old); }   // only our own throwaway shortcut
                    bool ok = RecycleBin.AddToFolder(new FolderCfg { id = "audit", name = "Audit", dir = fd, apps = new List<AppCfg>() }, false);
                    var lnk = Directory.GetFiles(fd, "*.lnk").FirstOrDefault(RecycleBin.IsShortcut);
                    log.Add("recycle shortcut " + ok + " " + (lnk != null ? Path.GetFileName(lnk) : "none"));
                    if (lnk != null)
                    {
                        var sp = new StackPanel { Width = 120, Margin = new Thickness(16) };
                        sp.Children.Add(new Image { Source = IconCache.Get(lnk, 96), Width = 72, Height = 72 });
                        sp.Children.Add(new TextBlock { Text = "Recycle Bin", Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) });
                        var bd = new Border { Child = sp, Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x32)), CornerRadius = new CornerRadius(18) };
                        bd.Measure(new Size(200, 200)); bd.Arrange(new Rect(bd.DesiredSize)); bd.UpdateLayout(); Save(bd, Path.Combine(outDir, "recycle-in-folder.png")); shots++;
                    }
                }
                catch (Exception ex) { log.Add("recycle FAIL " + ex.Message); problems++; }
            }
            catch (Exception ex) { log.Add("FAIL " + ex); problems++; }
            finally { log.Insert(0, "problems " + problems + " shots " + shots); File.WriteAllLines(Path.Combine(outDir, "audit.txt"), log); File.WriteAllLines(Path.Combine(outDir, "texts.tsv"), dump, new System.Text.UTF8Encoding(false)); app.Shutdown(problems == 0 ? 0 : 1); }
        };
        return app.Run();
    }
    static void Save(FrameworkElement fe, string path)
    {
        var rtb = new RenderTargetBitmap((int)Math.Ceiling(fe.ActualWidth), (int)Math.Ceiling(fe.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        var dv = new DrawingVisual(); using (var dc = dv.RenderOpen()) { dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x24)), null, new Rect(0, 0, fe.ActualWidth, fe.ActualHeight)); dc.DrawRectangle(new VisualBrush(fe), null, new Rect(0, 0, fe.ActualWidth, fe.ActualHeight)); }
        rtb.Render(dv); var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(path)) enc.Save(fs);
    }
}
