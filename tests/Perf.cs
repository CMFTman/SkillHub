using System.Windows;
using System.Windows.Controls;
using System.Reflection;
using System.Diagnostics;
using System.IO;
static class Perf
{
    public static void Run()
    {
        var s = new Stopwatch(); s.Start(); var data = Scanner.Scan(Scanner.Defaults().Where(Directory.Exists), []); Console.WriteLine("scan " + s.ElapsedMilliseconds + " count " + data.Files.Count);
        var db = new Store(Directory.CreateTempSubdirectory().FullName); var app = new Application(); var w = new Library(db);
        var root = (FrameworkElement)w.Content;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        T Field<T>(string key) => (T)typeof(Library).GetField(key, flags).GetValue(w);
        void Layout() { root.Measure(new Size(1360, 830)); root.Arrange(new Rect(0, 0, 1360, 830)); root.UpdateLayout(); }
        Layout();
        void Measure(string label, Action action) { s.Restart(); long before = GC.GetAllocatedBytesForCurrentThread(); action(); Layout(); Console.WriteLine($"{label} {s.Elapsed.TotalMilliseconds:F1} ms {(GC.GetAllocatedBytesForCurrentThread() - before) / 1024} KiB"); }
        Measure("rescan", () => { if (Scanner.Scan(Scanner.Defaults().Where(Directory.Exists), data.Files).Files.Count != data.Files.Count) throw new Exception("counts"); });
        Measure("index write", () => db.Index(data.Files));
        Measure("index read", () => { if (!db.Cache().SequenceEqual(data.Files)) throw new Exception("cache"); });
        Measure("apply", () => w.Apply(data)); w.ChangeView(0); Layout();
        var list = Field<ScrollViewer>("listing"); var items = Field<StackPanel>("items");
        Measure("scroll20", () => { for (int i = 1; i <= 20; i++) { list.ScrollToVerticalOffset(60 * i); Layout(); } });
        void WheelTest(ScrollViewer v, string label)
        {
            if (v.ScrollableHeight < 1 || SystemParameters.WheelScrollLines <= 0) return;
            v.ScrollToTop(); Layout();
            double step = SystemParameters.WheelScrollLines * 20d;
            Measure(label, () =>
            {
                for (int j = 0; j < 20; j++)
                {
                    v.RaiseEvent(new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, -120) { RoutedEvent = UIElement.PreviewMouseWheelEvent });
                    Layout();
                    WheelFrames.Advance(v, 1.0 / 60); Layout();
                }
            });
            for (int k = 0; k < 45; k++) { WheelFrames.Advance(v, 1.0 / 60); Layout(); }
            if (Math.Abs(v.VerticalOffset - Math.Min(v.ScrollableHeight, 20 * step)) > 1) throw new Exception("lost input " + label);
            v.ScrollToTop(); Layout();
        }
        WheelTest(list, "list 20 wheel ticks");
        WheelTest(Field<ScrollViewer>("reader"), "reader 20 wheel ticks");
        var old = items.Children[0];
        foreach (var name in new[] { "scientific-writing", "matplotlib", "literature-review", "scientific-writing", "matplotlib", "literature-review" })
        {
            var f = data.Files.FirstOrDefault(x => x.Name == name); if (f != null) Measure("select " + name, () => w.Select(f));
        }
        bool same = ReferenceEquals(old, items.Children[0]);
        foreach (string q in new[] { "data", "analysis", "" }) Measure("filter " + q, () => { typeof(Library).GetField("activeQuery", flags).SetValue(w, q); typeof(Library).GetMethod("Draw", flags).Invoke(w, null); });
        var clone = new Snapshot { Files = data.Files.Select(x => x with { }).ToList() };
        var first = Field<Canvas>("viewport").Children[0];
        Measure("unchanged", () => w.Apply(clone));
        bool preserved = ReferenceEquals(first, Field<Canvas>("viewport").Children[0]);
        Measure("cards", () => w.ChangeView(1));
        if (!same) throw new Exception("selection rebuilt list");
        if (!preserved) throw new Exception("unchanged data rebuilt list");
        if (Field<ScrollViewer>("reader").Visibility != Visibility.Collapsed) throw new Exception("hidden document still laid out");
        foreach (int view in new[] { 0, 1 })
        {
            w.ChangeView(view); Layout();
            var canvas = Field<Canvas>("viewport");
            if (canvas.Children.Count < 1 || canvas.Children.Count > 50) throw new Exception("unbounded viewport");
            list.ScrollToEnd(); Layout();
            if (!canvas.Children.OfType<Border>().Any(x => x.Tag as string == data.Files.OrderBy(x => x.Name).Last().Path)) throw new Exception("missing last row");
            list.ScrollToTop(); Layout();
        }
        w.ChangeView(0); Layout();
        var big = data.Files.OrderByDescending(f => f.Size).First();
        Measure("long " + big.Size, () => w.Select(big));
        var doc = Field<StackPanel>("detail").Children.OfType<RichTextBox>().Single().Document;
        int total = Reader.Render(big.Body).Blocks.Count;
        if (total > 60 && doc.Blocks.Count == total) throw new Exception("large page blocks first paint");
        var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
        var frame = new System.Windows.Threading.DispatcherFrame();
        dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        System.Windows.Threading.Dispatcher.PushFrame(frame);
        if (total != doc.Blocks.Count) throw new Exception("partial page");
        Console.WriteLine("complete blocks " + total);
        var another = big with { Hash = "alternate", Path = big.Path, Body = big.Body + "\n\n### New revision" };
        var revision = new Snapshot { Files = data.Files.Select(x => x.Path == big.Path ? another : x).ToList() };
        w.Apply(revision); Layout();
        var cancelled = Field<StackPanel>("detail").Children.OfType<RichTextBox>().Single().Document;
        int partialCount = cancelled.Blocks.Count;
        var nextFile = data.Files.First(f => f.Path != big.Path);
        w.Select(nextFile); Layout();
        var nextFrame = new System.Windows.Threading.DispatcherFrame();
        dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(() => nextFrame.Continue = false));
        System.Windows.Threading.Dispatcher.PushFrame(nextFrame);
        if (cancelled.Blocks.Count != partialCount || w.Current != nextFile) throw new Exception("outdated render");
        Console.WriteLine("PASS stale document cancelled");
        var tree = Field<StackPanel>("branches");
        var open = Field<HashSet<string>>("openFolders");
        var pack = data.Files.FirstOrDefault(x => x.Name == "literature-review");
        if (pack != null)
        {
            var path = Path.GetDirectoryName(pack.Path);
            while ((path = Path.GetDirectoryName(path)) != null) open.Add(path);
            var rebuild = typeof(Library).GetMethod("BuildNav", flags);
            Measure("tree open", () => rebuild.Invoke(w, null)); WheelTest((ScrollViewer)Field<DockPanel>("left").Children[0], "tree 20 wheel ticks");
            var row = tree.Children[0]; var nav = Field<StackPanel>("nav"); var firstLink = nav.Children[0];
            Measure("tree repeat", () => rebuild.Invoke(w, null));
            if (firstLink != nav.Children[0]) throw new Exception("navigation recreated");
            if (row != tree.Children[0]) throw new Exception("unchanged directory rows replaced");
        }
        if (items.Children.Count > 50) throw new Exception("unbounded visual list"); w.Stop(); if (db.Load().For(nextFile.Id).Last == 0) throw new Exception("missing history"); Console.WriteLine("PASS history and virtual views");
    }
}





