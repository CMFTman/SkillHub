using System.Windows.Input;
using System.Windows.Documents;
public static class StyleKit
{
    static readonly Dictionary<string, Brush> colors = new();
    static readonly Dictionary<string, Geometry> shapes = new();
    public static Brush Ink = ColorOf("#211E1C"), Paper = ColorOf("#FFFDF9"), Side = ColorOf("#FBF8F4"), Line = ColorOf("#E6E1DB"), Soft = ColorOf("#F0ECE6"), Muted = ColorOf("#706962");
    public static Brush ColorOf(string hex) { if (colors.TryGetValue(hex, out var brush)) return brush; var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return colors[hex] = b; }
    public static FontFamily Serif = new("Georgia, SimSun"), Sans = new("Segoe UI, Microsoft YaHei UI");
    public static TextBlock T(string text, double size = 15, bool bold = false, Brush fg = null) => new() { Text = text, FontSize = size, FontFamily = Serif, FontWeight = bold ? FontWeights.Bold : FontWeights.Normal, Foreground = fg ?? Ink, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    public static StackPanel Row(params UIElement[] items) { var r = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; foreach (var x in items) r.Children.Add(x); return r; }
    public static DockPanel Bar(UIElement left, UIElement right = null) { var d = new DockPanel(); if (right != null) { DockPanel.SetDock(right, Dock.Right); d.Children.Add(right); } d.Children.Add(left); return d; }
    public static Border Box(UIElement child, Brush bg = null, double pad = 0, double radius = 0) => new() { Child = child, Background = bg, Padding = new(pad), CornerRadius = new(radius) };
    public static SmoothScroll Scroll(UIElement e) => new(e);
    public static Border Rule() => new() { Background = Line, Height = 1, Margin = new(0, 6, 0, 6) };
    public static Border Btn(object label, Action action, string tip = null, bool active = false, bool outline = false)
    {
        UIElement content = label is string s ? T(s, 15) : (UIElement)label;
        var bg = active ? Soft : Brushes.Transparent;
        var b = Box(content, bg, 0, 7); b.Padding = new(10, 8, 10, 8); b.Margin = new(2); b.Cursor = Cursors.Hand; b.ToolTip = tip; b.Focusable = true; b.BorderBrush = Line; b.BorderThickness = new(outline ? 1 : 0);
        b.MouseEnter += (_, _) => b.Background = ColorOf("#EDE8E0"); b.MouseLeave += (_, _) => b.Background = bg;
        b.MouseLeftButtonDown += (_, e) => { e.Handled = true; b.Focus(); };
        b.MouseLeftButtonUp += (_, e) => { e.Handled = true; action(); };
        b.KeyDown += (_, e) => { if (e.Key is Key.Return or Key.Space) { e.Handled = true; action(); } };
        return b;
    }
    public static UIElement Icon(string name, double n = 19)
    {
        string path = Glyphs.Paths.TryGetValue(name, out var custom) ? custom : name switch
        {
            "power" => "M12,2 V12 M7,5 A9,9 0 1 0 17,5",
            "book" => "M2,5 Q8,3 12,6 Q17,3 22,5 V20 Q17,18 12,21 Q7,18 2,20 Z M12,6 V21",
            "pen" => "M4,16 L16,4 L20,8 L8,20 L3,21 Z M14,6 L18,10 M4,16 L8,20",
            "image" => "M2,5 H22 V20 H2 Z M3,17 L9,10 L14,15 L17,12 L22,17 M16,8 h1",
            "bars" => "M2,21 H22 M4,21 V14 H7 V21 M10,21 V9 H13 V21 M16,21 V3 H19 V21",
            "dna" => "M5,2 C5,13 19,11 19,22 M19,2 C19,13 5,11 5,22 M5,4 H19 M7,8 H17 M7,16 H17 M5,20 H19",
            "bulb" => "M9,17 C9,14 5,14 5,9 A7,7 0 1 1 19,9 C19,14 15,14 15,17 Z M9,20 H15 M11,22 H13",
            "code" => "M8,6 L2,12 L8,18 M16,6 L22,12 L16,18 M14,3 L10,21",
            "folder" => "M2,5 H9 L11,8 H22 V20 H2 Z M2,10 H22",
            "star" => "M12,2 L15,9 23,10 17,15 19,22 12,18 5,22 7,15 1,10 9,9 Z",
            "clock" => "M12,2 A10,10 0 1 0 12.01,2 M12,6 V12 L16,15",
            "gear" => "M10.1,2 H13.9 L14.5,4.5 16,5.2 18.3,3.9 20.9,6.5 19.6,8.8 20.2,10.2 22.5,10.8 V14 L20.1,14.6 19.4,16.1 20.6,18.3 18,20.8 15.8,19.5 14.3,20.1 13.7,22.5 H10.3 L9.7,20.1 8.2,19.5 6,20.8 3.4,18.3 4.6,16.1 3.9,14.6 1.5,14 V10.8 L3.8,10.2 4.4,8.8 3.1,6.5 5.7,3.9 8,5.2 9.5,4.5 Z M8.4,12.2 A3.6,3.6 0 1 0 15.6,12.2 A3.6,3.6 0 1 0 8.4,12.2",
            "search" => "M10,2 A8,8 0 1 0 10.01,2 M16,16 L22,22",
            "layers" => "M1,7 L12,1 23,7 12,13 Z M1,12 L12,18 23,12 M1,17 L12,23 23,17",
            "list" => "M3,5 H4 M8,5 H22 M3,12 H4 M8,12 H22 M3,19 H4 M8,19 H22",
            "grid" => "M3,3 H10 V10 H3 Z M14,3 H21 V10 H14 Z M3,14 H10 V21 H3 Z M14,14 H21 V21 H14 Z",
            "columns" => "M2,3 H22 V21 H2 Z M7,3 V21 M14,3 V21",
            "sketch" => "M1,18 L5,5 Q14,1 24,7 Q32,1 43,5 L47,18 Q36,15 24,20 Q14,15 1,18 Z M24,7 V20 M3,16 L6,4 M42,4 L45,16 M1,19 Q14,17 24,21 Q36,17 47,19 M9,7 Q15,5 21,9 M8,10 Q14,8 21,11 M7,13 Q13,10 21,14 M27,9 Q33,5 39,7 M27,11 Q34,8 40,10 M27,14 Q34,10 41,13",
            _ => "M5,2 H15 L20,7 V22 H5 Z M15,2 V7 H20 M9,12 H16 M9,16 H14"
        };
        if (!shapes.TryGetValue(path, out var shape)) { shape = Geometry.Parse(path); shape.Freeze(); shapes[path] = shape; }
        var p = new System.Windows.Shapes.Path { Data = shape, Stroke = Ink, StrokeThickness = name == "sketch" ? .45 : 1.55, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        var canvas = new Canvas { Width = name == "sketch" ? 48 : 24, Height = 24 }; canvas.Children.Add(p);
        return new Viewbox { Child = canvas, Height = n, Width = name == "sketch" ? 2 * n : n, VerticalAlignment = VerticalAlignment.Center };
    }
    public static TextBlock Mark(string text, string query, int size, bool bold)
    {
        var block = T("", size, bold); block.TextTrimming = TextTrimming.CharacterEllipsis; block.MaxHeight = size * (bold ? 2.85 : 5.5); block.LineHeight = size * 1.35;
        string[] terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (terms.Length == 0) { block.Text = text; return block; }
        int last = 0; foreach (Match m in Regex.Matches(text, string.Join("|", terms.Select(Regex.Escape)), RegexOptions.IgnoreCase)) { block.Inlines.Add(text[last..m.Index]); block.Inlines.Add(new Run(m.Value) { Background = ColorOf("#F9E5AC") }); last = m.Index + m.Length; }
        block.Inlines.Add(text[last..]); return block;
    }
}



