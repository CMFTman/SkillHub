using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class TopChecks
{
    public static void Run(SkillFile sample)
    {
        var db = new Store(Directory.CreateTempSubdirectory().FullName);
        var win = new Library(db);
        var root = (FrameworkElement)win.Content;
        var data = new Snapshot();
        for (int i = 0; i < 38; i++)
            data.Files.Add(sample with { Id = "s" + i, Path = sample.Path + i, Name = "example-" + i, Body = string.Concat(Enumerable.Repeat("## Section\n\nText\n\n", 30)) });
        T Get<T>(string name) => (T)typeof(Library).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(win);
        void Layout() { root.Measure(new Size(1220, 720)); root.Arrange(new Rect(0, 0, 1220, 720)); root.UpdateLayout(); }
        void Check(bool ok, string label) { if (!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }
        void Click(UIElement el) => el.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
        Border Button(SmoothScroll scroll) => ((Grid)scroll.Parent).Children.OfType<Border>().Single();
        var list = Get<SmoothScroll>("listing"); var reader = Get<SmoothScroll>("reader");
        Layout(); win.Apply(data); Layout();
        Check(list.Parent is Grid && reader.Parent is Grid, "back-to-top overlays");
        var a = Button(list); var b = Button(reader);
        Check(a.Visibility == Visibility.Collapsed, "hidden at top");
        list.ScrollToEnd(); Layout();
        Check(a.Visibility == Visibility.Visible && list.VerticalOffset > 0, "cards show top control");
        double saved = list.VerticalOffset;
        win.Select(data.Files.Last()); Layout();
        reader.ScrollToEnd(); Layout();
        Check(b.Visibility == Visibility.Visible, "long detail shows top control");
        Click(b); Layout();
        Check(reader.VerticalOffset == 0 && b.Visibility == Visibility.Collapsed, "detail jumps to top");
        Click(Get<StackPanel>("detail").Children[0]); Layout();
        Check(Math.Abs(list.VerticalOffset - saved) < 1, "back preserves card position");
        Click(a); Layout();
        Check(list.VerticalOffset == 0 && a.Visibility == Visibility.Collapsed, "cards jump to top");
        win.ChangeView(0); Layout();
        list.ScrollToEnd(); reader.ScrollToEnd(); Layout();
        Check(list.VerticalOffset > 0 && reader.VerticalOffset > 0 && a.Visibility == Visibility.Collapsed && b.Visibility == Visibility.Visible, "only right pane shows back to top");
        double middlePosition=list.VerticalOffset;Click(b);Layout();
        Check(reader.VerticalOffset==0 && b.Visibility==Visibility.Collapsed && list.VerticalOffset==middlePosition,"right returns without moving middle");
        win.ChangeView(1); Layout(); list.ScrollToEnd(); Layout();
        Check(a.Visibility == Visibility.Visible, "card button returns on view change");
        win.Select(data.Files.First()); Layout(); reader.ScrollToEnd(); Layout();
        reader.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, 120) { RoutedEvent = UIElement.PreviewMouseWheelEvent });
        WheelFrames.Advance(reader, 0.016); Layout(); Click(b);
        for (int i = 0; i < 24; i++) { WheelFrames.Advance(reader, 0.016); Layout(); }
        Check(reader.VerticalOffset == 0 && b.Visibility == Visibility.Collapsed, "interrupts active inertia");
        win.Stop();
    }
}


