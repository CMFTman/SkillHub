using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media.Effects;
using static StyleKit;

public partial class Library
{
    // Keep the button outside the scrolling content and its animated transform.
    event Action ViewModeChanged;
    Grid WithTopButton(SmoothScroll view, string area)
    {
        var overlay = new Grid();
        overlay.SetBinding(VisibilityProperty, new System.Windows.Data.Binding("Visibility") { Source = view });
        overlay.Children.Add(view);
        var arrow = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M3,2 H19 M4,13 L11,6 18,13 M11,6 V21"),
            Stroke = Paper,
            StrokeThickness = 1.8,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var button = new Border
        {
            Child = arrow,
            Width = 42,
            Height = 42,
            CornerRadius = new(21),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new(0, 0, 30, 17),
            Background = Ink,
            Cursor = Cursors.Hand,
            Focusable = true,
            Visibility = Visibility.Collapsed,
            ToolTip = "回到顶部",
            Effect = new DropShadowEffect { BlurRadius = 9, ShadowDepth = 2, Opacity = 0.2 }
        };
        AutomationProperties.SetName(button, area + "回到顶部");
        button.MouseEnter += (_, _) => button.Background = ColorOf("#514B44");
        button.MouseLeave += (_, _) => button.Background = Ink;
        button.MouseLeftButtonDown += (_, e) => { button.CaptureMouse(); e.Handled = true; };
        button.MouseLeftButtonUp += (_, e) =>
        {
            bool click = !button.IsMouseCaptured || button.IsMouseOver;
            button.ReleaseMouseCapture();
            if (click) view.ScrollToTop();
            e.Handled = true;
        };
        button.KeyDown += (_, e) =>
        {
            if (e.Key is Key.Space or Key.Enter) { view.Focus(); view.ScrollToTop(); e.Handled = true; }
        };
        button.PreviewMouseWheel += (_, e) =>
        {
            view.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = PreviewMouseWheelEvent });
            e.Handled = true;
        };
        void UpdateButton()
        {
            var visible = (view == reader || state.View == 1) && view.Visibility == Visibility.Visible &&
                view.ScrollableHeight > 0 && view.VerticalOffset > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (button.Visibility != visible) button.Visibility = visible;
        }
        ViewModeChanged += UpdateButton;
        view.ScrollChanged += (_, e) => { if (e.OriginalSource == view) UpdateButton(); };
        overlay.Children.Add(button);
        return overlay;
    }
}


