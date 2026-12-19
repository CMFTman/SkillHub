using System.IO;
using System.Windows;
class Checks
{
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); }
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Contains("--bench")) { Perf.Run(); return; }
        var dir = Directory.CreateTempSubdirectory("SkillTests").FullName;
        var sub = Directory.CreateDirectory(dir + @"\.system\pack\skills\deep").FullName;
        File.WriteAllText(dir + "/SKILL.md", "---\nname: literature-review\ndescription: >\n  Many useful\n  books\n---\n# Title\nEEG");
        File.WriteAllText(sub + "/SKILL.md", "---\nname: [\n---\n正文");
        File.WriteAllText(dir + "/.system/SKILL.md", "Nested");
        var scan = Scanner.Scan([dir, sub, dir + "/offline"], []);
        Check(scan.Files.Count == 3 && scan.Errors.Count > 0, "nested, overlapped, offline");
        Check(scan.Files.Any(x => x.Desc == "正文") && scan.Files.Any(x => x.Desc == "Many useful books"), "yaml fallback");
        Check(Scanner.Scan([dir], scan.Files).Parsed == 0, "unchanged files");
        var sameSize = Path.Combine(sub, "SKILL.md"); var stamp = File.GetLastWriteTimeUtc(sameSize); var initial = File.ReadAllText(sameSize);
        File.WriteAllText(sameSize, initial.Replace("正文", "修改")); File.SetLastWriteTimeUtc(sameSize, stamp);
        Check(Scanner.Scan([dir], scan.Files).Files.Any(x => x.Desc == "修改"), "same-size same-timestamp change detected");
        File.WriteAllText(sameSize, initial);
        Check(new State().View == 1, "default cards"); var store = new Store(dir); var state = new State(); state.For("A").Note = "笔记"; store.Save(state); Check(store.Load().For("A").Note == "笔记", "sqlite restart");
        var bak = dir + "/backup.json"; store.Export(state, bak); Check(store.Read(bak).For("A").Note == "笔记", "backup");
        File.WriteAllText(bak, "{}"); try { store.Read(bak); throw new Exception("accepted invalid backup"); } catch (InvalidDataException) { }
        Check(store.Load().For("A").Note == "笔记", "bad backup protected");
        var u = scan.Files[0] with { Name = "测'试🪶", Body = "a\0b\r\n☆", Offline = true, Version = "" };
        var idx = new Store(Directory.CreateTempSubdirectory().FullName);
        idx.Index([u]); Check(idx.Cache().Single() == u, "binary index unicode, NUL and offline");
        idx.Index([]); Check(idx.Cache().Count == 0, "empty index reset");
        var legacy = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new[] { u });
        Check(IndexCodec.Decode(legacy).Single() == u, "legacy JSON cache read");
        Check(IndexCodec.Decode(IndexCodec.Encode([u])[..10]).Count == 0, "invalid cache ignored");
        var lit = scan.Files.Single(x => x.Name == "literature-review"); state.For(lit.Id).Note = "笔记";
        Check(Rules.Resolve(lit) == "book" && Rules.Resolve(lit with { Name = "qzx", Desc = "", Body = "" }) == "document", "icon fallback");
        string Match(string name, string desc = "") => Rules.Resolve(lit with { Name = name, Desc = desc, Body = "" });
        Check(Match("neurokit2") == "pulse" && Match("jupyter-notebook") == "notebook" && Match("matplotlib") == "chart", "specific tool names");
        Check(Match("my:EXCEL_LIVE_CONTROL") == "sheet" && Match("my-figma-utility") == "design", "aliases and delimiters");
        Check(Match("助手", "自动整理电子邮件") == "mail" && Match("my-journal") != "dna" && Match("digital-assets") != "branch", "CJK and token boundaries");
        Check(Match("my-skill", "manage PostgreSQL databases") == "database" && Match("tools/my-custom", "自动生成视频字幕") == "mic" && Match("data-pipeline") == "pipeline", "generic tokens defer to specific descriptions"); Check(Match("pdf", "video editing") == "pdf" && Match("custom", "create slides from text") == "slides", "name priority and description");
        Check(Search.Find(scan.Files, state, "literatuer EEG").Single().File == lit, "typo and Chinese");
        Check(!Search.Find(scan.Files, state, "笔记").Any(), "legacy notes excluded");
        Check(StyleKit.Mark("text", "", 14, false).MaxHeight >= 75, "longer previews");
        Check(Search.Find(scan.Files, state, "EEG").Single().File == lit, "body search");
        var real = Scanner.Scan(Scanner.Defaults(), []); Console.WriteLine("Disk files " + real.Files.Count + " issues " + real.Errors.Count);
        Console.WriteLine(string.Join("\n", real.Errors.Take(4)));
        state.Roots = [dir]; store.Save(state);
        var app = new Application(); TopChecks.Run(lit); BrowseChecks.Run(lit); MarkdownChecks.Run(); Gallery.Audit(real); var win = new Library(store); win.Apply(scan);
        var scroller = StyleKit.Scroll(new System.Windows.Controls.Border { Height = 3000 });
        scroller.Measure(new Size(300, 300)); scroller.Arrange(new Rect(0, 0, 300, 300)); scroller.UpdateLayout();
        void Wheel(int delta)
        {
            scroller.RaiseEvent(new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, delta) { RoutedEvent = UIElement.PreviewMouseWheelEvent });
            scroller.UpdateLayout();
        }
        Check(scroller.GetType().BaseType.FullName == "FluentWpfCore.Controls.SmoothScrollViewer", "FluentWpfCore control");
        if (SystemParameters.WheelScrollLines > 0)
        {
            double step = SystemParameters.WheelScrollLines * 20d;
            void Advance(int ms = 16) { WheelFrames.Advance(scroller, ms / 1000d); scroller.UpdateLayout(); }
            void Settle() { for (int i = 0; i < 40; i++) Advance(); }
            double Position() => scroller.VerticalOffset - ((System.Windows.Media.TranslateTransform)((UIElement)scroller.Content).RenderTransform).Y;
            Wheel(-120);
            if (SystemParameters.ClientAreaAnimation)
            {
                Advance(); Check(Position() > 0 && Position() < step, "animated movement");
                if (step <= 60) Check(scroller.VerticalOffset == 0, "visual before logical offset");
            }
            Settle(); Check(Math.Abs(scroller.VerticalOffset - Math.Min(step, scroller.ScrollableHeight)) < 0.5, "wheel travel");
            foreach (int rate in new[] { 60, 120, 144 })
            {
                scroller.ScrollToTop(); scroller.UpdateLayout();
                int changes = 0;
                System.Windows.Controls.ScrollChangedEventHandler handler = (_, args) => { if (args.VerticalChange != 0) changes++; };
                scroller.ScrollChanged += handler;
                Wheel(-120);
                double prev = 0;
                for (int j = 0; j < rate; j++)
                {
                    WheelFrames.Advance(scroller, 1d / rate); scroller.UpdateLayout();
                    double pos = Position();
                    if (pos < prev - 0.01 || pos > step + 0.1) throw new Exception("overshoot at " + rate);
                    prev = pos;
                }
                scroller.ScrollChanged -= handler;
                Check(Math.Abs(prev - Math.Min(step, scroller.ScrollableHeight)) < 0.1 && changes <= Math.Ceiling(step / 20) + 1, "travel and logical update bound at " + rate + "Hz");
            }
            for (int i = 0; i < 10; i++) { Wheel(-120); Advance(); }
            Settle(); Check(Math.Abs(scroller.VerticalOffset - Math.Min(11 * step, scroller.ScrollableHeight)) < 0.5, "continuous travel");
            Wheel(-120); Advance(); var before = Position(); Wheel(120); Advance();
            Check(Position() < before, "immediate reverse");
            scroller.ScrollToTop(); scroller.UpdateLayout(); Settle(); Check(Position() == 0, "cancel on navigation");
            for (int i = 0; i < 8; i++) Wheel(-15);
            Settle(); Check(Math.Abs(scroller.VerticalOffset - Math.Min(step, scroller.ScrollableHeight)) < 0.5, "precision burst");
            scroller.ScrollToEnd(); scroller.UpdateLayout(); Wheel(-120); Settle(); Wheel(120); Settle();
            Check(Math.Abs(scroller.VerticalOffset - Math.Max(0, scroller.ScrollableHeight - step)) < 0.5, "reverse from bottom");
        }
        var tree = SourceNode.Build([dir, sub], scan.Files);
        Check(tree.Count == 1 && tree.Single().Count == 3 && tree.Single().Children[".system"].Count == 2, "tree counts nested skills once");
        Check(tree.Single().Children[".system"].Children["pack"].Children["skills"].Children["deep"].Skill.Path == Path.Combine(sub, "SKILL.md"), "deep leaf");
        Check(!SourceNode.Contains(dir + "/pkg", dir + "/pkg2/SKILL.md"), "whole folder boundary");
        Check(Csv.Row(lit, state).Split(',').Length == 4, "no tag or category in CSV");
        var branches = (System.Windows.Controls.StackPanel)typeof(Library).GetField("branches", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(win);
        void Click(UIElement el) => el.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
        UIElement Child(int i, int j) => ((System.Windows.Controls.DockPanel)branches.Children[i]).Children[j];
        Click(Child(0, 0)); Check(branches.Children.Count == 1, "collapse root"); Click(Child(0, 0)); Click(Child(1, 0)); Check(branches.Children.Count == 3, "open nested folder");
        var middle = (System.Windows.Controls.StackPanel)typeof(Library).GetField("items", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(win);
        Click(Child(2, 1)); Check(win.Current?.Path == Path.Combine(sub, "SKILL.md"), "skip single container chain");
        Check(branches.Children.Count == 5, "chain opens");
        Click(Child(2, 1)); Check(branches.Children.Count == 5, "folder label keeps expanded branch open");
        Click(Child(2, 0)); Check(branches.Children.Count == 3, "arrow collapses expanded folder");
        Click(Child(2, 1)); Check(branches.Children.Count == 5, "folder label expands");
        Click(middle.Children[0]); Check(win.Current?.Name == ".system", "up skips containers and stops on local skill");
        Check(System.Windows.Shell.WindowChrome.GetWindowChrome(win) != null, "integrated title bar");
        int beforeRefresh = branches.Children.Count; win.Apply(scan); Check(beforeRefresh == 5 && branches.Children.Count == beforeRefresh, "preserve expanded state after refresh");
        Click(Child(0, 1)); Check(win.Current == lit, "own SKILL.md stays visible"); win.Select(lit); win.ChangeView(1); Check(win.Current == lit && store.Load().View == 1, "view continuity");
        Check(Csv.Row(lit, state).Contains("literature-review") && !Csv.Row(lit, state).Contains("笔记"), "csv privacy");
        Check(Reader.Render("# Head\n\n- list\n![](https://invalid.local/test.png)").Blocks.Count >= 2, "offline markdown");
        Check(Resources.List(sub, dir).Length == 0, "resource escape blocked");
        Check(Shell.ShouldHide(false) && !Shell.ShouldHide(true), "tray close vs exit");
        if (real.Files.Count > 0)
        {
            state.Roots = Scanner.Defaults().Where(Directory.Exists).ToList(); store.Save(state); win = new Library(store); win.ChangeView(0); win.Apply(real); Check(real.Files.Where(f => f.Name == "literature-review").All(f => f.Source.Contains("scientific-agent-skills")), "skill pack source");
            var realTree = (System.Windows.Controls.StackPanel)typeof(Library).GetField("branches", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(win);
            var agents = realTree.Children.OfType<System.Windows.Controls.DockPanel>().Select(x => x.Children[1]).OfType<System.Windows.Controls.Border>().FirstOrDefault(x => x.Tag is SourceNode n && n.Label == "Codex · skills");
            if (agents != null) { Click(agents); Check(win.Current != null, "Codex opens .system"); Click(((System.Windows.Controls.StackPanel)typeof(Library).GetField("nav", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(win)).Children[0]); }
            SettingsChecks.Run(win);
            var grid = (FrameworkElement)win.Content; grid.Measure(new Size(1360, 830)); grid.Arrange(new Rect(0, 0, 1360, 830)); win.ChangeView(1); grid.UpdateLayout(); Check(((System.Windows.Controls.Panel)grid).Background != null, "opaque reading surface");
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(1360, 830, 96, 96, System.Windows.Media.PixelFormats.Pbgra32); bmp.Render(grid); var png = new System.Windows.Media.Imaging.PngBitmapEncoder(); png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp)); using var fs = File.Create("../preview.png"); png.Save(fs);
            var listing = (SmoothScroll)typeof(Library).GetField("listing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(win);
            listing.ScrollToVerticalOffset(584); grid.UpdateLayout();
            var scrolled = new System.Windows.Media.Imaging.RenderTargetBitmap(1360, 830, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            scrolled.Render(grid); var shot = new System.Windows.Media.Imaging.PngBitmapEncoder(); shot.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(scrolled));
            using var outFile = File.Create("../top-preview.png"); shot.Save(outFile);
            win.ChangeView(0);
            win.Select(real.Files.FirstOrDefault(f=>f.Name=="literature-review")??real.Files[0]);
            grid.UpdateLayout();
            var reading=(SmoothScroll)typeof(Library).GetField("reader",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(win);
            listing.ScrollToVerticalOffset(584);reading.ScrollToVerticalOffset(465);grid.UpdateLayout();
            var splitShot=new System.Windows.Media.Imaging.RenderTargetBitmap(1360,830,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            splitShot.Render(grid);var splitPng=new System.Windows.Media.Imaging.PngBitmapEncoder();splitPng.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(splitShot));
            using var splitFile=File.Create("../split-top.png");splitPng.Save(splitFile);
        }
        Check(Shell.CheckInstallation() == 0, "startup offline check");
        var prefix = dir + @"/plugins/cache/org/demo/";
        foreach (var ver in new[] { "1/", "2/", "" }) File.WriteAllText(Directory.CreateDirectory(prefix + ver + "skills/test").FullName + "/SKILL.md", "demo");
        var plug = Scanner.Scan([prefix], []).Files;
        Check(plug.Select(x => x.Id).Distinct().Count() == 2, "IDs separate raw path from plugin versions");
        Check(Scanner.Scan([sub + "/gone"], [lit with { Path = sub + "/gone/SKILL.md" }]).Files.Count == 1, "offline retention");
        Check(!Scanner.Local(@"C:relative") && !Scanner.Local(@"\\server\share"), "reject nonlocal paths");
        Parallel.Invoke(() => { for (int i = 0; i < 30; i++) store.Save(state); }, () => { for (int i = 0; i < 30; i++) store.Index(scan.Files); });
        Check(store.Load().For("A").Note == "笔记", "concurrent writes");
        var bad = dir + "/bad.json"; File.WriteAllText(bad, "{\"Format\":\"SkillHub-1\",\"Data\":{\"Roots\":[],\"Profiles\":{}}}");
        try { store.Read(bad); throw new Exception("partial backup accepted"); } catch (InvalidDataException) { }
        MarkdownChecks.Audit(real);
        var versions = plug.Where(x => x.Version != "").ToList(); var plugScan = new Snapshot { Files = plug };
        win = new Library(store);
        win.Apply(plugScan); win.Select(versions.First());
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(Library).GetField("tab", flags).SetValue(win, 2);
        typeof(Library).GetMethod("Details", flags).Invoke(win, null);
        var content = (System.Windows.Controls.StackPanel)typeof(Library).GetField("detail", flags).GetValue(win);
        content.Children.OfType<System.Windows.Controls.ComboBox>().Single().SelectedIndex = plug.IndexOf(versions.Last());
        Check(win.Current == versions.Last(), "version picker"); win.Stop();
        var compact = (FrameworkElement)win.Content; compact.Measure(new Size(800, 630)); compact.Arrange(new Rect(0, 0, 800, 630)); win.ChangeView(0);
        var logo = (System.Windows.Controls.Border)((System.Windows.Controls.DockPanel)((System.Windows.Controls.DockPanel)compact).Children[0]).Children[0];
        logo.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
        compact.UpdateLayout();
        Check(((FrameworkElement)typeof(Library).GetField("left", flags).GetValue(win)).ActualWidth > 100, "compact navigation available");
    }
}
















