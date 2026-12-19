using static StyleKit;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Ellipse = System.Windows.Shapes.Ellipse;
using System.Globalization;

public partial class Library
{
    readonly WrapPanel toolbar = new() { HorizontalAlignment = HorizontalAlignment.Right };
    static readonly string[] orders = ["默认", "相关度", "名称", "修改时间"];
    bool reverse, empty;
    Popup flyout;
    public static string FileSize(long bytes)
    {
        if (bytes > 0 && bytes < 11) return "< 0.01 KB";
        double num = bytes / 1024d; int i = 0;
        while (num >= 1024 && i < 2) { num /= 1024; i++; }
        return num.ToString("0.##", CultureInfo.InvariantCulture) + " " + new[] { "KB", "MB", "GB" }[i];
    }
    public static IEnumerable<Hit> Ordered(IEnumerable<Hit> input, State data, int order, bool invert, bool recent, bool hasQuery)
    {
        var rows = input.ToList();
        IEnumerable<Hit> sorted = order switch
        {
            1 => rows.OrderByDescending(h => h.Rank).ThenBy(h => h.File.Name, StringComparer.OrdinalIgnoreCase),
            2 => rows.OrderBy(h => h.File.Name, StringComparer.OrdinalIgnoreCase),
            3 => rows.OrderByDescending(h => h.File.Stamp).ThenBy(h => h.File.Name, StringComparer.OrdinalIgnoreCase),
            _ when recent => rows.OrderByDescending(h => data.For(h.File.Id).Last),
            _ when hasQuery => rows.OrderByDescending(h => h.Rank),
            _ => rows.OrderBy(h => Priority(h.File.Name))
        };
        return invert ? sorted.Reverse() : sorted;
    }
    static int Priority(string name) => name switch
    {
        "literature-review" => 0,
        "scientific-writing" => 1,
        "citation-management" => 2,
        "neurokit2" => 3,
        "matplotlib" => 4,
        "brainstorming" => 5,
        _ => 9
    };
    void ClearHistory()
    {
        historyFlush.Stop(); state.History.Clear();
        foreach (var p in state.Profiles.Values) p.Last = 0;
        Save(); Reset(); kind = "recent"; scope = "最近浏览"; BuildNav(); Draw();
    }
    static Border SwitchMark(bool active) => new() { Width = 32, Height = 18, CornerRadius = new(9), Background = active ? Ink : ColorOf("#CFCAC4"), VerticalAlignment = VerticalAlignment.Center, Child = new Ellipse { Width = 14, Height = 14, Fill = Paper, Margin = new(2), HorizontalAlignment = active ? HorizontalAlignment.Right : HorizontalAlignment.Left } };
    void RefreshTools()
    {
        toolbar.Children.Clear();
        if (kind == "recent" && (state.History.Count != 0 || state.Profiles.Values.Any(p => p.Last > 0)))
        {
            toolbar.Children.Add(Btn(T("清除历史", 14, false, Muted), ClearHistory, "立即清除浏览记录和搜索历史"));
        }
        if (kind != "star")
        {
            var track = SwitchMark(stars);
            var toggle = Btn(Row(T("仅收藏  ", 14), track), () => { stars = !stars; listing.ScrollToTop(); Draw(); }, stars ? "显示所有技能" : "只看已收藏的技能");
            toggle.Tag = "favorites"; toolbar.Children.Add(toggle);
        }
        Border button = null;
        button = Btn(T("排序  " + orders[sort] + (reverse ? " ↓" : " ▾"), 14), () => ShowSort(button), "选择排序方式", false, true);
        toolbar.Children.Add(button);
    }
    Border OrderMenu()
    {
        var panel = new StackPanel { Width = 186 };
        void Pick(string label, bool active, Action action)
        {
            var line = Bar(T(label, 15, active), T(active ? "✓" : "", 15, true));
            var opt = Btn(line, () => { if (flyout != null) flyout.IsOpen = false; action(); listing.ScrollToTop(); Draw(); }, null, active);
            panel.Children.Add(opt);
        }
        for (int i = 0; i < orders.Length; i++)
        {
            int index = i; Pick(orders[i], sort == i, () => { sort = index; if (index == 0) reverse = false; });
        }
        panel.Children.Add(Rule());
        string normal = sort switch { 1 => "高 → 低", 2 => "A → Z", 3 => "新 → 旧", _ => "" };
        string other = sort switch { 1 => "低 → 高", 2 => "Z → A", 3 => "旧 → 新", _ => "" };
        Pick("正序   " + normal, !reverse, () => reverse = false);
        Pick("反序   " + other, reverse, () => reverse = true);
        var box = Box(panel, Paper, 6, 11); box.BorderBrush = Line; box.BorderThickness = new(1);
        box.Margin = new(10, 4, 10, 12);
        box.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 12, ShadowDepth = 2, Opacity = .14 };
        return box;
    }
    void ShowSort(Border owner)
    {
        if (flyout != null) flyout.IsOpen = false;
        var menu = OrderMenu();
        flyout = new Popup { PlacementTarget = owner, Placement = PlacementMode.Bottom, HorizontalOffset = owner.ActualWidth - 210, StaysOpen = false, AllowsTransparency = true, Child = menu };
        menu.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { flyout.IsOpen = false; e.Handled = true; } };
        flyout.IsOpen = true;
        ((StackPanel)menu.Child).Children[sort].Focus();
    }
    void EmptyMessage()
    {
        var (icon, label, help) = activeQuery != "" ? ("search", "没有找到相关技能", "试试更短的关键词，或换个名称搜索。") :
            stars ? ("star", "这里还没有收藏", "关闭「仅收藏」即可查看其他技能。") :
            kind switch
            {
                "star" => ("star", "还没有收藏技能", "打开技能，点击名称旁的星标即可收藏。"),
                "recent" => ("clock", "还没有浏览记录", "打开过的技能会显示在这里。"),
                "dup" => ("layers", "没有同名技能", "发现同名技能或多个版本时，会在这里汇总。"),
                "folder" => ("folder", "此目录下没有技能", "可以返回上一级查看其他目录。"),
                _ => ("book", "技能库还是空的", "在右上角齿轮中添加含有 SKILL.md 的文件夹。")
            };
        var box = new StackPanel { Margin = new(16, 82, 16, 24), HorizontalAlignment = HorizontalAlignment.Center };
        box.Children.Add(Icon(icon, 46));
        var title = T(label, 21, true); title.Margin = new(0, 17, 0, 9); title.TextAlignment = TextAlignment.Center; box.Children.Add(title);
        var desc = T(help, 15, false, Muted); desc.TextAlignment = TextAlignment.Center; box.Children.Add(desc);
        items.Children.Add(box);
    }
}




