using static StyleKit;
public static class Csv
{
    public static string Row(SkillFile f, State s)
    {

        return string.Join(",", new[] { f.Name, f.Version, f.Source, f.Path }.Select(x => "\"" + (Regex.IsMatch(x, @"^\s*[=+\-@]") ? "'" : "") + x.Replace("\"", "\"\"") + "\""));
    }
}
public partial class Library
{
    void Done() { Save(); Draw(); if (state.View == 0 || back || expand) Details(); }
    void Menu(IEnumerable<string> names, Action<string> choose)
    {
        var menu = new ContextMenu(); foreach (string s in names) { var i = new MenuItem { Header = s }; i.Click += (_, _) => choose(s); menu.Items.Add(i); }
        menu.IsOpen = true;
    }
    public void Settings()
    {
        var dialog = SettingsWindow();
        dialog.Owner = this;
        dialog.ShowDialog();
    }

    Window SettingsWindow()
    {
        var d = new Window { Title = "Skill Hub · 设置", Icon = base.Icon, Width = Math.Min(630, SystemParameters.WorkArea.Width), Height = Math.Min(708, SystemParameters.WorkArea.Height * .92), Background = Paper, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize };
        System.Windows.Shell.WindowChrome.SetWindowChrome(d, new() { CaptionHeight = 54, ResizeBorderThickness = new(0), GlassFrameThickness = new(0), CornerRadius = new(0), UseAeroCaptionButtons = false });
        d.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) d.Close(); };
        var root = new DockPanel { Background = Paper };
        d.Content = Box(root, Paper); ((Border)d.Content).BorderBrush = Line; ((Border)d.Content).BorderThickness = new(1);
        void DockChild(UIElement element, Dock side) { DockPanel.SetDock(element, side); root.Children.Add(element); }
        var close = Btn(T("×", 23), d.Close, "关闭设置"); close.Padding = new(12, 3, 12, 3);
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(close, true);
        var title = Bar(Row(Icon("gear", 23), T("  设置", 22, true)), close);
        title.Height = 54; title.Margin = new(24, 0, 10, 0);
        DockChild(Box(title, Side), Dock.Top); DockChild(new Border { Height = 1, Background = Line }, Dock.Top);
        var b = new StackPanel { Margin = new(25, 5, 25, 12) };
        var dirs = Scanner.Defaults().Where(Directory.Exists).Concat(state.Roots).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var enabled = new HashSet<string>(state.Roots, StringComparer.OrdinalIgnoreCase);
        var paths = new StackPanel();
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        void Paths()
        {
            paths.Children.Clear();
            foreach (var path in dirs)
            {
                if (!counts.TryGetValue(path, out int count))
                {
                    var prefix = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
                    if (!Path.EndsInDirectorySeparator(prefix)) prefix += Path.DirectorySeparatorChar;
                    counts[path] = count = scan.Files.Count(f => f.Path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
                }
                var label = T(path, 14); label.FontFamily = Sans; label.TextTrimming = TextTrimming.CharacterEllipsis; label.TextWrapping = TextWrapping.NoWrap;
                var row = new DockPanel();
                var mark = SwitchMark(enabled.Contains(path)); DockPanel.SetDock(mark, Dock.Right); row.Children.Add(mark);
                var amount = T(count.ToString(), 14, false, Muted); amount.FontFamily = Sans; amount.Margin = new(8, 0, 14, 0); DockPanel.SetDock(amount, Dock.Right); row.Children.Add(amount);
                var icon = Box(Icon("folder", 18)); icon.Margin = new(0, 0, 11, 0); row.Children.Add(icon); row.Children.Add(label);
                paths.Children.Add(Btn(row, () => { if (!enabled.Remove(path)) enabled.Add(path); Paths(); }, path));
            }
            if (dirs.Count == 0) paths.Children.Add(Box(T("添加包含 SKILL.md 的文件夹", 15, false, Muted), null, 14));
        }
        var add = Btn(T("＋ 添加文件夹", 14), () =>
        {
            var pick = new Microsoft.Win32.OpenFolderDialog();
            if (pick.ShowDialog(d) != true) return;
            if (!Scanner.Safe(pick.FolderName)) { MessageBox.Show(d, "请选择可读取的本地文件夹。"); return; }
            if (!dirs.Contains(pick.FolderName, StringComparer.OrdinalIgnoreCase)) dirs.Add(pick.FolderName);
            enabled.Add(pick.FolderName); Paths();
        }, null, false, true);
        void Heading(string text, UIElement extra = null)
        {
            var row = Bar(T(text, 18, true), extra);
            row.Margin = new(0, 15, 0, 8); b.Children.Add(row);
        }
        void Group(StackPanel body)
        {
            var panel = Box(body, Side, 5, 9); panel.BorderBrush = Line; panel.BorderThickness = new(1); b.Children.Add(panel);
        }
        Heading("扫描目录", add); Paths(); Group(paths);
        Heading("启动"); var startup = new StackPanel(); TraySettings(startup); Group(startup);
        Heading("本地数据");
        var actions = new StackPanel(); Group(actions);
        void DataAction(string symbol, string text, Action run)
        {
            var row = Bar(Row(Icon(symbol, 18), T("   " + text, 15)), T("›", 18, false, Muted));
            actions.Children.Add(Btn(row, run));
        }
        void Write(string ext, Action<string> write)
        {
            var file = new Microsoft.Win32.SaveFileDialog { FileName = "SkillHub-" + DateTime.Now.ToString("yyyyMMdd") + "." + ext, Filter = ext + "|*." + ext };
            if (file.ShowDialog(d) == true) write(file.FileName);
        }
        DataAction("sheet", "导出技能清单 CSV", () => Write("csv", p => File.WriteAllLines(p, new[] { "名称,版本,来源,路径" }.Concat(scan.Files.Select(x => Csv.Row(x, state))), new UTF8Encoding(true))));
        DataAction("archive", "备份个人资料", () => Write("json", p => store.Export(state, p)));
        DataAction("clock", "从备份恢复…", () =>
        {
            var file = new Microsoft.Win32.OpenFileDialog { Filter = "SkillHub|*.json" }; if (file.ShowDialog(d) != true) return;
            var restored = store.Read(file.FileName);
            if (MessageBox.Show(d, "将替换个人资料、历史和扫描设置，当前状态会自动备份。继续？", "恢复", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            store.Export(state, Path.Combine(DataDir, "before-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff") + ".json"));
            store.Save(restored); state = restored; appliedRoots = null; d.Close(); Reset(); Listen(); Apply(scan); Refresh();
        });
        var present = scan.Files.Select(f => f.Id).ToHashSet();
        var missing = state.Profiles.Where(k => k.Value.Star && !present.Contains(k.Key)).ToArray();
        if (Current != null && missing.Length > 0) DataAction("star", "将缺失资料关联到当前技能", () => Menu(missing.Select(x => x.Key), key => { if (MessageBox.Show(d, "覆盖 " + Current.Name + " 的个人资料？", "关联", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { state.Profiles[Current.Id] = state.Profiles[key]; state.Profiles.Remove(key); d.Close(); Done(); } }));
        if (scan.Errors.Count > 0)
        {
            var error = T(string.Join("\n", scan.Errors.Take(30)), 13, false, Muted); error.Visibility = Visibility.Collapsed;
            b.Children.Add(Btn(T("扫描提示  ·  " + scan.Errors.Count + " 项  ▾", 14, false, Muted), () => error.Visibility = error.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible)); b.Children.Add(error);
        }
        var save = Btn(T("保存目录并重新扫描", 15, true, Ink), () => { state.Roots = dirs.Where(enabled.Contains).ToList(); Save(); Listen(); d.Close(); Refresh(); }, null, true, true);
        save.Padding = new(15, 10, 15, 10);
        var footer = Bar(T("目录变更将在保存后生效", 13, false, Muted), save); footer.Margin = new(26, 10, 23, 10);
        DockChild(Box(footer, Paper), Dock.Bottom); DockChild(new Border { Height = 1, Background = Line }, Dock.Bottom);
        root.Children.Add(Scroll(b));
        return d;
    }
    public static string DataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SkillHub");
    partial void TraySettings(StackPanel b);
}





