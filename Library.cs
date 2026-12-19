using static StyleKit;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
public partial class Library : Window
{
    readonly Store store;
    State state;
    Snapshot scan = new();
    Watch watch;
    readonly StackPanel nav = new(), items = new(), detail = new();
    readonly Grid grid = new();
    readonly TextBox query = new() { FontFamily = Sans, FontSize = 15, BorderThickness = new(0), Background = Brushes.Transparent, VerticalContentAlignment = VerticalAlignment.Center, MaxLength = 180 };
    readonly TextBlock status = T("", 12, false, Muted), head = T("", 21, true);
    readonly StackPanel views = Row();
    readonly SmoothScroll listing, reader;
    readonly SkillViewport viewport;
    readonly DispatcherTimer historyFlush = new() { Interval = TimeSpan.FromMilliseconds(650) };
    readonly DockPanel left = new(), mid = new();
    readonly DispatcherTimer delay = new() { Interval = TimeSpan.FromMilliseconds(135) };
    public SkillFile Current { get; private set; }
    string scope = "全部技能", kind = "", activeQuery = "";
    int sort, tab; bool narrowNav, collapse, expand, busy, repeat, back, stars;
    readonly Dictionary<string, string> icons = new();
    public Library(Store db)
    {
        store = db; state = db.Load();
        Title = "Skill Hub"; Width = Math.Min(1380, SystemParameters.WorkArea.Width); Height = Math.Min(870, SystemParameters.WorkArea.Height); MinWidth = 720; MinHeight = 510; WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Paper; FontFamily = Sans; Foreground = Ink;
        var root = new DockPanel { Background = Paper }; Content = root;
        var brand = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/SkillHub;component/SkillHub.png")); base.Icon = brand; var logo = Btn(Row(new Image { Source = brand, Width = 28, Height = 28 }, T("  Skill Hub", 22, true)), () => { if (((FrameworkElement)Content).ActualWidth < 1030) narrowNav = !narrowNav; else collapse = !collapse; expand = false; Layout(); }, "折叠或展开导航");
        var hint = T("搜索技能", 15, false, Muted); hint.IsHitTestVisible = false; var qwrap = new Grid(); qwrap.Children.Add(hint); qwrap.Children.Add(query); query.TextChanged += (_, _) => hint.Visibility = query.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden; var findBar = new DockPanel(); findBar.Children.Add(Box(Icon("search", 16), null, 2)); qwrap.Margin = new(7, 0, 0, 0); findBar.Children.Add(qwrap); var input = Box(Bar(findBar, T(" Ctrl K ", 13, false, Muted)), Paper, 6, 8); input.BorderBrush = Line; input.BorderThickness = new(1); input.Margin = new(8); input.MaxWidth = 600; input.HorizontalAlignment = HorizontalAlignment.Stretch;
        query.ToolTip = "搜索名称、简介、正文"; query.TextChanged += (_, _) => { delay.Stop(); delay.Start(); };
        delay.Tick += (_, _) => { delay.Stop(); activeQuery = query.Text.Trim(); listing.ScrollToTop(); back = expand = false; Layout(); Draw(); };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control) { query.Focus(); query.SelectAll(); e.Handled = true; } if (e.Key == Key.System && e.SystemKey == Key.Up && folder != "") { Navigate(ParentLevel()); e.Handled = true; } if (e.Key == Key.Escape) { expand = false; back = false; Layout(); } };
        query.KeyDown += (_, e) => { if (e.Key == Key.Enter) { delay.Stop(); Remember(); activeQuery = query.Text.Trim(); Draw(); } };
        var top = new DockPanel { Background = Side, LastChildFill = true }; top.Children.Add(logo);
        var tools = Row(Btn("↻", Refresh, "重新扫描"), views, Btn(Icon("gear", 21), Settings, "设置")); DockPanel.SetDock(tools, Dock.Right); top.Children.Add(tools); input.MouseLeftButtonDown += (_, _) => query.Focus(); top.Children.Add(input);
        IntegrateTitle(top, root); DockPanel.SetDock(top, Dock.Top); root.Children.Add(top);
        status.Margin = new(14, 5, 12, 5); status.TextTrimming = TextTrimming.CharacterEllipsis; status.TextWrapping = TextWrapping.NoWrap; DockPanel.SetDock(status, Dock.Bottom); root.Children.Add(status); root.Children.Add(grid);
        foreach (double w in new[] { 220, 4, 360, 4, 0 }) grid.ColumnDefinitions.Add(new() { Width = w == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(w) });
        void Put(UIElement el, int col) { Grid.SetColumn(el, col); grid.Children.Add(el); }
        left.Background = Side; left.Children.Add(Scroll(nav)); nav.Margin = new(8, 14, 8, 8); Put(left, 0);
        foreach (int i in new[] { 1, 3 }) Put(new GridSplitter { Background = Line, Width = 2, HorizontalAlignment = HorizontalAlignment.Center, ResizeBehavior = GridResizeBehavior.PreviousAndNext, ResizeDirection = GridResizeDirection.Columns }, i);
        var title = Bar(head, toolbar); void FitTitle() { DockPanel.SetDock(toolbar, title.ActualWidth < 510 ? Dock.Bottom : Dock.Right); }
        title.SizeChanged += (_, _) => FitTitle(); title.Margin = new(12, 9, 6, 8); DockPanel.SetDock(title, Dock.Top); mid.Children.Add(title);
        listing = Scroll(items); viewport = new SkillViewport(listing); historyFlush.Tick += (_, _) => Save(); items.Margin = new(7, 0, 7, 64); mid.Children.Add(WithTopButton(listing, "技能列表")); Put(mid, 2);
        reader = Scroll(detail); detail.Margin = new(24, 18, 22, 68); Put(WithTopButton(reader, "技能详情"), 4);
        SizeChanged += (_, _) => Layout();
    }
    void Remember() { var s = query.Text.Trim(); if (s == "") return; state.History.Remove(s); state.History.Insert(0, s); state.History = state.History.Take(20).ToList(); historyFlush.Start(); }
    void Save() { historyFlush.Stop(); store.Save(state); }
    bool stopped;
    string[] appliedRoots;
    bool SameData(Snapshot next) => appliedRoots != null && appliedRoots.SequenceEqual(state.Roots) && scan.Files.SequenceEqual(next.Files);
    public async void Start()
    {
        status.Text = "正在加载本地技能…";
        var initial = state.Roots.ToArray();
        try
        {
            var cached = await Task.Run(store.Cache);
            if (stopped) return;
            if (!busy && initial.SequenceEqual(state.Roots) && scan.Files.Count == 0) Apply(new Snapshot { Files = cached });
        }
        catch (Exception e) { status.Text = e.Message; }
        if (!stopped) { Listen(); Refresh(); }
    }
    void Listen() { watch?.Dispose(); watch = new Watch(state.Roots, () => Dispatcher.BeginInvoke(Refresh)); }
    public void Stop() { stopped = true; watch?.Dispose(); delay.Stop(); Save(); }
    public async void Refresh()
    {
        if (stopped) return;
        if (busy) { repeat = true; return; }
        var previousStatus = status.Text.Split("    新增")[0]; busy = true; status.Text = "正在扫描本地技能…";
        try
        {
            var roots = state.Roots.ToArray(); var prev = scan.Files;
            var next = await Task.Run(() => Scanner.Scan(roots, prev));
            if (!roots.SequenceEqual(state.Roots)) { repeat = true; return; }
            var old = prev.ToDictionary(x => x.Path, StringComparer.OrdinalIgnoreCase);
            int add = next.Files.Count(x => !old.ContainsKey(x.Path));
            int diff = next.Files.Count(x => old.TryGetValue(x.Path, out var v) && v.Hash != x.Hash);
            if (stopped) return;
            if (!SameData(next))
            {
                Apply(next);
                await Task.Run(() => store.Index(next.Files));
                if (!roots.SequenceEqual(state.Roots)) { repeat = true; return; }
            }
            else { scan.Errors = next.Errors; status.Text = previousStatus; }
            status.Text += $"    新增 {add}   变化 {diff}   缺失 {prev.Count + add - next.Files.Count}   提示 {next.Errors.Count}";
            status.ToolTip = string.Join("\n", next.Errors.Take(25));
        }
        catch (Exception e) { status.Text = e.Message; }
        finally { busy = false; if (repeat) { repeat = false; Refresh(); } }
    }
    public void Apply(Snapshot next)
    {
        if (SameData(next)) { scan.Errors = next.Errors; return; }
        appliedRoots = state.Roots.ToArray();
        scan = next; roots = SourceNode.Build(state.Roots, scan.Files); treeRows.Clear(); icons.Clear(); foreach (var x in scan.Files) icons[x.Path] = Rules.Resolve(x);
        Current = scan.Files.FirstOrDefault(x => x.Path == Current?.Path) ?? scan.Files.FirstOrDefault(x => x.Id == Current?.Id) ?? scan.Files.FirstOrDefault(x => x.Name == "literature-review") ?? scan.Files.FirstOrDefault();
        Layout(); BuildNav(); Draw(); if (state.View == 0 || back || expand) Details();
    }
    int lastView = -1;
    double navWidth = 267, listWidth = 360;
    void Layout()
    {
        bool single = back || expand;
        bool narrow = ((FrameworkElement)Content).ActualWidth < 1030;
        bool showNav = !expand && (narrow ? narrowNav : !collapse);
        var cols = grid.ColumnDefinitions;
        if (cols[0].ActualWidth >= 145) navWidth = cols[0].ActualWidth;
        if (cols[2].ActualWidth is > 240 and < 550 && cols[2].Width.IsAbsolute) listWidth = cols[2].ActualWidth;
        bool split = !empty && state.View == 0 && !single && !(narrow && showNav) && ((FrameworkElement)Content).ActualWidth >= 880;
        reader.Visibility = single || split ? Visibility.Visible : Visibility.Collapsed;
        mid.Visibility = single ? Visibility.Collapsed : Visibility.Visible;
        left.Visibility = showNav ? Visibility.Visible : Visibility.Collapsed;
        double[] widths = [showNav ? Math.Min(400, navWidth) : 0, showNav ? 4 : 0, single ? 0 : split ? Math.Clamp(listWidth, 260, Math.Max(270, ((FrameworkElement)Content).ActualWidth - (showNav ? 270 : 0) - 420)) : -1, split ? 4 : 0, single || split ? -1 : 0];
        for (int i = 0; i < 5; i++) { cols[i].MinWidth = 0; cols[i].MaxWidth = double.PositiveInfinity; cols[i].Width = widths[i] < 0 ? new(1, GridUnitType.Star) : new(widths[i]); }
        if (showNav) { cols[0].MinWidth = 150; cols[0].MaxWidth = 400; }
        if (split) { cols[2].MinWidth = 250; cols[2].MaxWidth = 520; cols[4].MinWidth = 340; }
        ViewModeChanged?.Invoke();
        if (lastView == state.View) return;
        items.Margin = new(7, 0, 7, state.View == 1 ? 64 : 5);

        lastView = state.View;
        views.Children.Clear();
        foreach (int i in new[] { 1, 0 }) views.Children.Add(Btn(Icon(i == 1 ? "grid" : "columns"), () => ChangeView(i), i == 1 ? "卡片" : "三栏", state.View == i));
    }
    public void ChangeView(int i) { state.View = i == 0 ? 0 : 1; expand = back = false; Save(); Layout(); Draw(); if (state.View == 0) Details(); }
    public void Select(SkillFile f)
    {
        Current = f; state.For(f.Id).Last = DateTime.UtcNow.Ticks; tab = 0; Remember(); historyFlush.Stop(); historyFlush.Start();
        narrowNav = false; back = state.View != 0 || ((FrameworkElement)Content).ActualWidth < 880;
        if (back || ((FrameworkElement)Content).ActualWidth < 1030) Layout();
        if (kind == "recent") Draw(); else viewport.Highlight(f.Path);
        Details(); reader.ScrollToTop();
    }

    void Reset() { narrowNav = false; folder = kind = ""; stars = false; scope = "全部技能"; back = expand = false; query.Clear(); delay.Stop(); activeQuery = ""; }
    void BuildNav()
    {
        int slot = 0;
        void Link(string text, string icon, string type)
        {
            int index = slot++;
            bool active = kind == type;
            if (index < nav.Children.Count && nav.Children[index] is Border old && old.Tag is bool flag && flag == active) return;
            var b = Btn(Bar(T(text, 16), null), () => { Reset(); kind = type; scope = text; listing.ScrollToTop(); Layout(); BuildNav(); Draw(); }, text, active); b.Tag = active;
            var dock = (DockPanel)b.Child; var im = Box(Icon(icon), null, 2); im.Margin = new(0, 0, 10, 0); dock.Children.Insert(0, im); if (index < nav.Children.Count) nav.Children.RemoveAt(index); nav.Children.Insert(index, b);
        }
        Link("全部技能", "layers", ""); Link("我的收藏", "star", "star"); Link("最近浏览", "clock", "recent"); Link("同名与版本", "columns", "dup");
        if (branches.Parent == null) nav.Children.Add(Rule()); Sources();
    }
    void Draw()
    {
        RefreshTools(); items.Children.Clear(); head.Text = scope; head.ToolTip = folder == "" ? scope : folder; head.TextWrapping = TextWrapping.NoWrap; head.TextTrimming = TextTrimming.CharacterEllipsis;
        var level = ShowLevel(); var dirs = items.Children.OfType<Border>().Count(x => x.Tag is SourceNode);
        var dup = kind == "dup" ? scan.Files.GroupBy(f => f.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase) : null;
        var files = scan.Files.Where(f =>
        {
            state.Profiles.TryGetValue(f.Id, out var p);
            return (!(stars || kind == "star") || p?.Star == true) && (kind != "recent" || p?.Last > 0) && (kind != "dup" || dup.Contains(f.Name)) && (level == null || level.Contains(f.Path));
        });
        IEnumerable<Hit> hits = Search.Find(files, state, activeQuery);
        var groups = Ordered(hits, state, sort, reverse, kind == "recent", activeQuery != "").GroupBy(h => h.File.Name, StringComparer.OrdinalIgnoreCase).ToList();
        bool noResults = groups.Count == 0 && dirs == 0;
        if (empty != noResults) { empty = noResults; if (empty) back = expand = false; Layout(); }
        if (groups.Count > 0 && !groups.Any(g => g.Any(h => h.File.Path == Current?.Path))) { Current = groups.First().First().File; tab = 0; if (state.View == 0 || back || expand) Details(); reader.ScrollToTop(); }
        status.Text = (level == null ? "" : $"{dirs} 个文件夹    ·    ") + $"{groups.Count} 组  /  {groups.Sum(g => g.Count())} 份文件    ·    库内 {scan.Files.Count} 份    " + string.Join("  ", new[] { folder, stars ? "收藏" : "" }.Where(x => x != ""));
        if (groups.Count == 0) { Current = null; Details(); if (empty || activeQuery != "") EmptyMessage(); return; }
        items.Children.Add(viewport);
        viewport.Bind(groups.Count, state.View, i =>
        {
            var group = groups[i];
            var h = group.FirstOrDefault(x => x.File.Path == Current?.Path) ?? group.First(); var f = h.File; var p = state.For(f.Id);
            UIElement line;
            if (state.View == 1)
            {
                var card = new DockPanel { Margin = new(5, 4, 5, 3) };
                var heading = new DockPanel { Margin = new(0, 0, 0, 7) };
                var star = Btn(T(p.Star ? "★" : "☆", 21, false, p.Star ? ColorOf("#926320") : Muted), () => { p.Star = !p.Star; Done(); }, p.Star ? "取消收藏" : "添加收藏");
                star.Padding = new(4, 1, 4, 1); star.Tag = "card-star";
                DockPanel.SetDock(star, Dock.Right); heading.Children.Add(star);
                heading.Children.Add(Icon(icons[f.Path], 27));
                var name = Mark((f.Offline ? "[离线] " : "") + f.Name + (group.Count() > 1 ? "  ×" + group.Count() : ""), activeQuery, 17, true);
                name.Margin = new(10, 0, 2, 0); heading.Children.Add(name); DockPanel.SetDock(heading, Dock.Top); card.Children.Add(heading);
                var origin = T(f.Source, 13, false, Muted); origin.TextWrapping = TextWrapping.NoWrap; origin.TextTrimming = TextTrimming.CharacterEllipsis;
                var meta = Bar(origin, T(f.Version == "" ? "" : "   " + f.Version, 13, false, Muted)); meta.Margin = new(0, 7, 0, 1);
                DockPanel.SetDock(meta, Dock.Bottom); card.Children.Add(meta);
                var desc = Mark(h.Snippet, activeQuery, 14, false); desc.VerticalAlignment = VerticalAlignment.Top; card.Children.Add(desc);
                line = card;
            }
            else
            {
                var stack = new StackPanel { Margin = new(12, 3, 2, 3) };
                stack.Children.Add(Mark((f.Offline ? "[离线] " : "") + (p.Star ? "★ " : "") + f.Name + (group.Count() > 1 ? "  ×" + group.Count() : ""), activeQuery, 17, true));
                stack.Children.Add(Mark(h.Snippet, activeQuery, 14, false));
                var row = new DockPanel();
                row.Children.Add(Icon(icons[f.Path], 32)); row.Children.Add(stack);
                line = row;
            }
            var b = Btn(line, () => Select(f), f.Name + "\n\n" + f.Desc + "\n\n" + f.Path, Current?.Path == f.Path, state.View == 1); b.MinHeight = 86; if (b.ToolTip is string help) b.ToolTip = new ToolTip { Content = T(help, 14), MaxWidth = 460 };
            if (state.View == 1) { b.Width = 277; b.MinHeight = 182; b.Margin = new(6); }
            b.Tag = f.Path; return b;
        });
    }
    partial void Details();
}














