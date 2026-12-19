using static StyleKit;
using System.Windows.Documents;
using System.Diagnostics;
public static class Resources
{
    public static string[] List(string root, string path)
    {
        if (!Scanner.Safe(root) || !Scanner.Safe(path)) return []; var rel = Path.GetRelativePath(root, path);
        if (Path.IsPathRooted(rel) || rel.StartsWith("..") || Scanner.Link(root)) return [];
        var curr = root; foreach (var part in rel.Split(Path.DirectorySeparatorChar)) { curr = Path.Combine(curr, part); if (Scanner.Link(curr)) return []; }
        return Directory.EnumerateFileSystemEntries(path).Where(x => !Scanner.Link(x)).OrderByDescending(Directory.Exists).ThenBy(Path.GetFileName).ToArray();
    }
}
public static class Reader
{
    public static FlowDocument Render(string source, bool raw = false, int first = int.MaxValue, Action<IEnumerator<Block>> resume = null)
    {
        var doc = new FlowDocument { FontFamily = raw ? new FontFamily("Consolas") : Serif, FontSize = raw ? 14 : 17, Foreground = Ink, TextAlignment = TextAlignment.Left, PagePadding = new(0) };
        if (raw) { doc.Blocks.Add(new Paragraph(new Run(source))); return doc; }
        var it = Blocks(source).GetEnumerator();
        for (int n = 0; n < first; n++)
        {
            if (!it.MoveNext()) { it.Dispose(); return doc; }
            doc.Blocks.Add(it.Current);
        }
        resume?.Invoke(it);
        return doc;
    }
    static IEnumerable<Block> Blocks(string source) => NativeMarkdown.Parse(source);
}
public partial class Library
{
    bool raw;
    int renderGeneration;
    readonly LinkedList<(string hash, bool raw, RichTextBox box)> pages = new();
    RichTextBox Page(SkillFile file)
    {
        for (var n = pages.First; n != null; n = n.Next)
        {
            if (n.Value.hash == file.Hash && n.Value.raw == raw)
            {
                pages.Remove(n); pages.AddFirst(n); return n.Value.box;
            }
        }
        IEnumerator<Block> pending = null;
        var page = new RichTextBox(Reader.Render(file.Body, raw, file.Body.Length > 24000 ? 16 : int.MaxValue, it => pending = it))
        {
            IsReadOnly = true,
            IsUndoEnabled = false,
            IsDocumentEnabled = true,
            Background = Paper,
            BorderThickness = new(0),
            Padding = new(0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        bool originalRaw = raw;
        void Cache()
        {
            if (file.Size >= 128 * 1024) return;
            pages.AddFirst((file.Hash, originalRaw, page));
            if (pages.Count > 5) pages.RemoveLast();
        }
        if (pending == null) Cache();
        else
        {
            int generation = renderGeneration;
            void More()
            {
                if (generation != renderGeneration || stopped) { pending.Dispose(); return; }
                long start = Stopwatch.GetTimestamp();
                page.BeginChange();
                try
                {
                    do
                    {
                        if (!pending.MoveNext()) { pending.Dispose(); Cache(); return; }
                        page.Document.Blocks.Add(pending.Current);
                    } while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < 6);
                }
                finally { page.EndChange(); }
                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(More));
            }
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(More));
        }
        return page;
    }
    void Open(string path) { if (Scanner.Safe(path)) Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { path } }); }
    partial void Details()
    {
        renderGeneration++; var b = detail.Children; b.Clear();
        if (empty) return;
        if (back || expand) b.Add(Btn("←  返回", () => { back = expand = false; Layout(); Details(); }));
        if (Current is not { } f) { b.Add(T("选择一个技能，查看使用说明。", 19)); return; }
        if (f.Offline) b.Add(T("目录暂不可用 · 正在阅读本地缓存", 15, true)); var p = state.For(f.Id); string dir = Path.GetDirectoryName(f.Path);
        var icon = icons[f.Path];
        var tools = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        tools.Children.Add(Btn("复制名称", () => { Clipboard.SetText(f.Name); status.Text = "已复制 " + f.Name; }, null, false, true));
        tools.Children.Add(Btn("打开目录", () => Open(dir), null, false, true));
        tools.Children.Add(Btn("⤢", () => { expand = !expand; Layout(); Details(); }, "放大阅读"));
        var banner = new DockPanel(); banner.Children.Add(Icon(icon == "book" ? "sketch" : icon, 64)); banner.Children.Add(tools); b.Add(banner);
        b.Add(Bar(T(f.Name, 34, true), Btn(p.Star ? "★" : "☆", () => { p.Star = !p.Star; Done(); }, "收藏")));
        var chips = new WrapPanel { Margin = new(0, 12, 0, 14) };
        foreach (var s in new[] { f.Source }) { var chip = Box(T(s, 14), ColorOf(chips.Children.Count == 0 ? "#F3EBF6" : "#ECF1E1"), 6, 6); chip.Margin = new(0, 0, 9, 3); chips.Children.Add(chip); }
        b.Add(chips);
        var copies = scan.Files.Where(x => x.Name.Equals(f.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (copies.Length > 1)
        {
            var picker = new ComboBox { ItemsSource = copies.Select(x => x.Version + "  " + x.Path).ToArray(), SelectedIndex = Array.IndexOf(copies, f), Margin = new(0, 2, 0, 6) };
            picker.SelectionChanged += (_, _) => { if (picker.SelectedIndex >= 0) { Current = copies[picker.SelectedIndex]; Draw(); Details(); } };
            b.Add(T(copies.All(x => x.Hash == f.Hash) ? "同名文件 · 内容相同" : "同名文件 · 内容不同", 13, false, Muted)); b.Add(picker);
        }
        var tabs = new WrapPanel(); string[] titles = ["使用说明", "资源文件", "基本信息"];
        for (int i = 0; i < titles.Length; i++) { int j = i; var t = Btn(T(titles[i], 15, i == tab), () => { tab = j; Details(); }); if (i == tab) { t.BorderBrush = Ink; t.BorderThickness = new(0, 0, 0, 2); t.CornerRadius = new(0); } tabs.Children.Add(t); }
        b.Add(tabs); b.Add(Rule());
        if (tab == 0)
        {
            b.Add(Btn(raw ? "返回排版" : "查看原文", () => { raw = !raw; Details(); }));
            b.Add(Page(f));
        }
        else if (tab == 1)
        {
            void Files(string path, StackPanel list)
            {
                foreach (var x in global::Resources.List(dir, path))
                {
                    if (Directory.Exists(x)) { var child = new StackPanel { Margin = new(14, 0, 0, 0) }; var node = new Expander { Header = Path.GetFileName(x), Content = child, Margin = new(4) }; node.Expanded += (_, _) => { if (child.Children.Count == 0) Files(x, child); }; list.Children.Add(node); }
                    else list.Children.Add(Btn(Path.GetFileName(x), () => { if (Scanner.Safe(x)) Process.Start(new ProcessStartInfo("explorer.exe") { Arguments = "/select,\"" + x + "\"" }); }, "在资源管理器中定位"));
                }
            }
            var tree = new StackPanel(); Files(dir, tree); b.Add(tree);
        }
        else foreach (var row in new[] { ("名称", f.Name), ("安装来源", f.Source), ("版本", f.Version), ("路径", f.Path), ("文件大小", FileSize(f.Size)), ("修改时间", new DateTime(f.Stamp, DateTimeKind.Utc).ToLocalTime().ToString("g")), ("依赖环境", f.Requires) }) { b.Add(T(row.Item1, 14, false, Muted)); b.Add(Box(T(row.Item2 == "" ? "未声明" : row.Item2, 16), null, 7)); }
    }
}



