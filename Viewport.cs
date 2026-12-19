using static StyleKit;

// Keep the scroll extent stable, but only construct controls near the viewport.
public sealed class SkillViewport : Canvas
{
    readonly ScrollViewer scroll;
    readonly Dictionary<int, Border> live = new();
    int count, mode;
    int lastStart = -1, lastStop = -1;
    double lastWidth = -1;
    Func<int, Border> build;
    public SkillViewport(ScrollViewer viewer)
    {
        scroll = viewer;
        SizeChanged += (_, _) => UpdateRows();
        scroll.ScrollChanged += (_, e) => { if (e.OriginalSource == scroll) UpdateRows(); };
    }
    int Columns => mode == 1 ? Math.Max(1, (int)(ActualWidth / 284)) : 1;
    double RowSize => mode switch { 1 => 208, _ => 146 };
    public void Bind(int size, int view, Func<int, Border> create)
    {
        lastStart = -1; Children.Clear(); live.Clear(); count = size; mode = view; build = create; InvalidateVisual();
        UpdateRows();
    }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (mode == 1) return;
        for (int i = 1; i < count; i++) dc.DrawRectangle(Line, null, new Rect(8, i * RowSize - 2, Math.Max(0, ActualWidth - 16), 1));
    }
    public void Highlight(string path)
    {
        foreach (var b in live.Values)
        {
            var bg = (string)b.Tag == path ? Soft : Brushes.Transparent;
            b.SetCurrentValue(ControlBrushProperty, bg);
            if (!b.IsMouseOver) b.Background = bg;
        }
    }
    public static readonly DependencyProperty ControlBrushProperty = DependencyProperty.RegisterAttached("ControlBrush", typeof(Brush), typeof(SkillViewport));
    void UpdateRows()
    {
        if (build == null || Parent == null) return;
        int columns = Columns;
        var height = ((count + columns - 1) / columns) * RowSize;
        if (Height != height) Height = height;
        if (ActualWidth < 1 || scroll.ViewportHeight < 1) return;
        var offset = scroll.VerticalOffset - TranslatePoint(new Point(), (UIElement)scroll.Content).Y;
        offset = Math.Min(offset, Math.Max(0, height - scroll.ViewportHeight));
        int start = Math.Max(0, (int)(offset / RowSize) - 2) * columns;
        int stop = Math.Min(count, Math.Max(0, (int)Math.Ceiling((offset + scroll.ViewportHeight) / RowSize) + 2) * columns);
        if (start == lastStart && stop == lastStop && ActualWidth == lastWidth) return;
        bool resized = lastWidth != ActualWidth;
        lastStart = start; lastStop = stop; lastWidth = ActualWidth;
        foreach (var i in live.Keys.Where(i => i < start || i >= stop).ToArray())
        {
            Children.Remove(live[i]); live.Remove(i);
        }
        for (int i = start; i < stop; i++)
        {
            if (!live.TryGetValue(i, out var b))
            {
                b = build(i);
                b.SetValue(ControlBrushProperty, b.Background);
                b.MouseLeave += (_, _) => b.Background = (Brush)b.GetValue(ControlBrushProperty);
                live.Add(i, b); Children.Add(b);
            }
            else if (!resized) continue;
            b.Width = Math.Max(1, ActualWidth / columns - b.Margin.Left - b.Margin.Right);
            b.Height = RowSize - b.Margin.Top - b.Margin.Bottom - 3;
            SetLeft(b, (i % columns) * (ActualWidth / columns)); SetTop(b, i / columns * RowSize);
        }
    }
}


