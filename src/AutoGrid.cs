using System;
using System.Windows;
using System.Windows.Controls;

// v0.13.2 a responsive card grid: as many columns as fit (each at least MinItemWidth), cards stretch to fill the row, reflows on resize
class AutoGrid : Panel
{
    public double MinItemWidth = 280, Gap = 12; public int MaxColumns = 6; public bool Uniform;   // Uniform: every card as tall as the tallest one (rows line up)
    public int Columns { get; private set; }
    int Cols(double w) { if (double.IsInfinity(w) || double.IsNaN(w) || w <= 0) return 1; return Math.Max(1, Math.Min(MaxColumns, (int)Math.Floor((w + Gap) / (MinItemWidth + Gap)))); }
    protected override Size MeasureOverride(Size avail)
    {
        int n = InternalChildren.Count; double w = double.IsInfinity(avail.Width) ? (MinItemWidth + Gap) * 3 - Gap : avail.Width;
        int c = Cols(w); Columns = c; double iw = Math.Max(1, (w - Gap * (c - 1)) / c);
        double h = 0, rowH = 0, mx = 0;
        for (int i = 0; i < n; i++) { InternalChildren[i].Measure(new Size(iw, double.PositiveInfinity)); mx = Math.Max(mx, InternalChildren[i].DesiredSize.Height); }
        for (int i = 0; i < n; i++)
        {
            rowH = Math.Max(rowH, Uniform ? mx : InternalChildren[i].DesiredSize.Height);
            if ((i + 1) % c == 0 || i == n - 1) { h += rowH + (i == n - 1 ? 0 : Gap); rowH = 0; }
        }
        return new Size(w, h);
    }
    protected override Size ArrangeOverride(Size fin)
    {
        int n = InternalChildren.Count; int c = Cols(fin.Width); Columns = c; double iw = Math.Max(1, (fin.Width - Gap * (c - 1)) / c);
        double y = 0, mx = 0; for (int i = 0; i < n; i++) mx = Math.Max(mx, InternalChildren[i].DesiredSize.Height);
        for (int r = 0; r * c < n; r++)
        {
            double rowH = Uniform ? mx : 0; for (int i = r * c; i < Math.Min(n, r * c + c); i++) rowH = Math.Max(rowH, InternalChildren[i].DesiredSize.Height);
            for (int i = r * c; i < Math.Min(n, r * c + c); i++) InternalChildren[i].Arrange(new Rect((i - r * c) * (iw + Gap), y, iw, rowH));
            y += rowH + Gap;
        }
        return fin;
    }
}
