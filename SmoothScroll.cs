using FluentWpfCore.Controls;
using FluentWpfCore.ScrollPhysics;
using System.Windows.Input;

// Skill Hub owns only input scaling and lifecycle. FluentWpfCore owns the
// physics, frame scheduling and synchronization with the virtualized view.
public sealed class SmoothScroll : SmoothScrollViewer
{
    public SmoothScroll(UIElement content)
    {
        Content = content;
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        Physics = new ExponentialScrollPhysics { DecayRate = 20, StopThreshold = 0.9 };
        PreviewMouseWheel += Wheel;
        PreviewMouseDown += (_, _) => StopRendering();
        PreviewKeyDown += (_, _) => StopRendering();
    }

    void Wheel(object sender, MouseWheelEventArgs args)
    {
        if (args.Handled || Keyboard.Modifiers != ModifierKeys.None || ScrollableHeight <= 0 || args.Delta == 0) return;
        int lines = SystemParameters.WheelScrollLines;
        args.Handled = true;
        if (lines == 0) return;
        double delta = args.Delta / 120d * (lines < 0 ? ViewportHeight : lines * 20d);
        if (!SystemParameters.ClientAreaAnimation)
        {
            StopRendering();
            ScrollInfo?.SetVerticalOffset(Math.Clamp(VerticalOffset - delta, 0, ScrollableHeight));
            return;
        }
        HandleScroll(delta, 0, args.Delta % 120 != 0);
    }

    public new void ScrollToTop() { StopRendering(); base.ScrollToTop(); }
}
