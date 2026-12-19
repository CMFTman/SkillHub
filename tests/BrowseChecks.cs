using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.IO;
static class BrowseChecks
{
    public static void Run(SkillFile f)
    {
        void Assert(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); }
        Assert(Library.FileSize(1024) == "1 KB" && Library.FileSize(1572864) == "1.5 MB" && Library.FileSize(1073741824) == "1 GB" && Library.FileSize(10) == "< 0.01 KB", "size units");
        var tmp = Directory.CreateTempSubdirectory().FullName;
        var db = new Store(tmp); var state = new State { View = 2 }; var path = tmp + "/old.json";
        state.For(f.Id).Star = true; state.For(f.Id).Last = 7; state.History.Add("foo"); db.Export(state, path);
        var old = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path)); old["Data"].AsObject().Remove("LayoutRevision"); File.WriteAllText(path, old.ToJsonString());
        var updated = db.Read(path); Assert(updated.View == 1 && updated.For(f.Id).Star, "legacy list backup to cards");
        var hits = new[] { new Hit(f with { Name = "bravo", Stamp = 42 }, "", 1), new Hit(f with { Name = "alpha", Stamp = 3 }, "", 8) };
        foreach (int i in new[] { 0, 1, 2, 3 })
        {
            var asc = Library.Ordered(hits, state, i, false, false, false).ToArray(); var rev = Library.Ordered(hits, state, i, true, false, false);
            Assert(asc.First().File.Name == (i == 1 || i == 2 ? "alpha" : "bravo") && asc.Reverse().SequenceEqual(rev), "order " + i);
        }
        var win = new Library(db); win.Apply(new Snapshot());
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        T Field<T>(string key) => (T)typeof(Library).GetField(key, flags).GetValue(win);
        void Click(UIElement el) => el.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
        string[] labels = ["技能库还是空的", "还没有收藏技能", "还没有浏览记录", "没有同名技能"];
        Assert(Field<StackPanel>("views").Children.Count == 2, "only two views");
        for (int i = 0; i < 4; i++)
        {
            Click(Field<StackPanel>("nav").Children[i]);
            var empty = (StackPanel)Field<StackPanel>("items").Children[0];
            Assert(empty.Children.OfType<TextBlock>().Any(t => t.Text == labels[i]), labels[i]);
        }
        db.Save(updated); win = new Library(db); win.Apply(new Snapshot { Files = [f, f with { Name = "other", Id = "other", Path = tmp + "/SKILL.md" }] });
        var page = (FrameworkElement)win.Content;
        page.Measure(new Size(1360, 830)); page.Arrange(new Rect(0, 0, 1360, 830)); page.UpdateLayout();
        var card = Field<SkillViewport>("viewport").Children.OfType<Border>().Single(x => (string)x.Tag == f.Path);
        var star = ((DockPanel)((DockPanel)card.Child).Children[0]).Children[0];
        Click(star); Assert(!db.Load().For(f.Id).Star && !Field<bool>("back"), "unstar without opening");
        page.UpdateLayout();
        card = Field<SkillViewport>("viewport").Children.OfType<Border>().Single(x => (string)x.Tag == f.Path);
        Click(((DockPanel)((DockPanel)card.Child).Children[0]).Children[0]); Assert(db.Load().For(f.Id).Star, "star from card");
        Click(Field<WrapPanel>("toolbar").Children[0]); Assert(Field<TextBlock>("status").Text.Contains("1 组"), "favorites switch");
        Click(Field<StackPanel>("nav").Children[2]);
        Assert(Field<WrapPanel>("toolbar").Children.Count == 3, "clear history on recent only");
        Click(Field<WrapPanel>("toolbar").Children[0]);
        var clean = db.Load(); Assert(clean.History.Count == 0 && clean.For(f.Id).Last == 0 && clean.For(f.Id).Star, "history cleared, favorite retained");
        win.ChangeView(0); Assert(db.Load().View == 0, "remember columns");
        var menu = (Border)typeof(Library).GetMethod("OrderMenu", flags).Invoke(win, null);
        var frame = new Border { Background = StyleKit.Side, Padding = new Thickness(14), Child = menu };
        frame.Measure(new Size(300, 500)); frame.Arrange(new Rect(frame.DesiredSize)); frame.UpdateLayout();
        var bmp = new RenderTargetBitmap((int)frame.ActualWidth, (int)frame.ActualHeight, 96, 96, PixelFormats.Pbgra32); bmp.Render(frame);
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp)); using var fs = File.Create("../sort-preview.png"); png.Save(fs);
        Click(((StackPanel)menu.Child).Children[3]); Click(((StackPanel)menu.Child).Children[6]); Assert(Field<int>("sort") == 3 && Field<bool>("reverse"), "popup actions");
        win.Stop();
    }
}


