using System;
using System.Windows;
using System.Windows.Controls;

public static class SettingLabelRules
{
    // A setting's own title: the semi-bold labels SRow and the language row use (15–15.5),
    // and the About facts (14.5). Section headers are 13. Page titles are 24. Slider readouts
    // ("100%", "×1.08", "144 Hz") share the title weight but are values, not names.
    public static bool IsTitle(TextBlock tb)
    {
        if (tb == null || tb.FontWeight != FontWeights.SemiBold) return false;
        if (tb.FontSize < 14.4 || tb.FontSize >= 20) return false;
        string t = (tb.Text ?? "").Trim();
        if (t.Length < 2 || IsValue(t)) return false;
        if (Inside(tb, "game-row") || Inside(tb, "search-")) return false;
        return true;
    }

    // A button that is the setting itself (reset, report a bug, add a game), not a control inside a row.
    public static bool IsAction(Button b)
    {
        if (b == null) return false;
        string s = b.Content as string;
        if (s == null) return false;
        s = s.Trim();
        if (s.Length < 2 || IsValue(s)) return false;
        if (Inside(b, "srow:") || Inside(b, "game-row") || Inside(b, "search-")) return false;
        return true;
    }

    public static bool IsSection(TextBlock tb)
    {
        if (tb == null || tb.FontWeight != FontWeights.SemiBold) return false;
        if (tb.FontSize < 12.5 || tb.FontSize >= 14) return false;
        string t = (tb.Text ?? "").Trim();
        if (t.Length < 2) return false;
        if (Inside(tb, "srow:") || Inside(tb, "game-row") || Inside(tb, "set:lang") || Inside(tb, "about-fact") || Inside(tb, "search-")) return false;
        return LogicalTreeHelper.GetParent(tb) is StackPanel;
    }

    public static bool IsValue(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        text = text.Trim();
        int i = 0;
        if (text.Length > 0 && (text[0] == '\u00D7' || text[0] == 'x' || text[0] == 'X')) i++;
        if (i >= text.Length || !char.IsDigit(text[i])) return false;
        while (i < text.Length && char.IsDigit(text[i])) i++;
        if (i < text.Length && (text[i] == '.' || text[i] == ','))
        {
            i++;
            if (i >= text.Length || !char.IsDigit(text[i])) return false;
            while (i < text.Length && char.IsDigit(text[i])) i++;
        }
        while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
        if (i >= text.Length) return true;
        string rest = text.Substring(i);
        return rest == "%" || rest.Equals("px", StringComparison.OrdinalIgnoreCase) || rest.Equals("hz", StringComparison.OrdinalIgnoreCase);
    }

    public static bool Shown(DependencyObject d)
    {
        while (d != null)
        {
            var ui = d as UIElement;
            if (ui != null && ui.Visibility != Visibility.Visible) return false;
            d = LogicalTreeHelper.GetParent(d) as DependencyObject;
        }
        return true;
    }

    public static bool Inside(DependencyObject d, string tagPrefix)
    {
        while (d != null)
        {
            var fe = d as FrameworkElement;
            if (fe != null)
            {
                var t = fe.Tag as string;
                if (t != null && (t == tagPrefix || t.StartsWith(tagPrefix))) return true;
            }
            d = LogicalTreeHelper.GetParent(d) as DependencyObject;
        }
        return false;
    }
}
