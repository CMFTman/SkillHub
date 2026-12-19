using System.Windows.Shell;
using static StyleKit;
public partial class Library
{
    void IntegrateTitle(DockPanel bar, DockPanel root)
    {
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 47,
            ResizeBorderThickness = new(5),
            GlassFrameThickness = new(0),
            CornerRadius = new(0),
            UseAeroCaptionButtons = false
        });
        bar.Height = 54;
        foreach (UIElement el in bar.Children) WindowChrome.SetIsHitTestVisibleInChrome(el, true);
        Border Caption(string glyph, string label, Action run)
        {
            var text = T(glyph, 12); text.FontFamily = new FontFamily("Segoe MDL2 Assets");
            text.HorizontalAlignment = HorizontalAlignment.Center;
            var b = Btn(text, run, label); b.Width = 40; b.Height = 34; b.Padding = new(0); b.Margin = new(1);
            System.Windows.Automation.AutomationProperties.SetName(b, label);
            return b;
        }
        var maximize = Caption("\uE922", "最大化", () =>
        {
            if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
            else SystemCommands.MaximizeWindow(this);
        });
        var close = Caption("\uE8BB", "关闭到托盘", Close);
        close.MouseEnter += (_, _) => { close.Background = ColorOf("#B93931"); ((TextBlock)close.Child).Foreground = Brushes.White; };
        close.MouseLeave += (_, _) => ((TextBlock)close.Child).Foreground = Ink;
        var controls = Row(new Border { Width = 1, Height = 22, Background = Line, Margin = new(7, 0, 7, 0) },
            Caption("\uE921", "最小化", () => SystemCommands.MinimizeWindow(this)), maximize, close);
        controls.Margin = new(0, 0, 5, 0);
        WindowChrome.SetIsHitTestVisibleInChrome(controls, true);
        DockPanel.SetDock(controls, Dock.Right); bar.Children.Insert(1, controls);
        var space = new Border { Width = 58, Background = Brushes.Transparent };
        bar.Children.Insert(2, space);
        StateChanged += (_, _) =>
        {
            bool full = WindowState == WindowState.Maximized;
            root.Margin = full ? SystemParameters.WindowResizeBorderThickness : new Thickness(0);
            ((TextBlock)maximize.Child).Text = full ? "\uE923" : "\uE922";
            maximize.ToolTip = full ? "还原" : "最大化";
        };
    }
}

