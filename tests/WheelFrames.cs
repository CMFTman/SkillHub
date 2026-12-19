using System.Reflection;
using System.Windows.Controls;
static class WheelFrames
{
    public static void Advance(ScrollViewer v, double seconds) => v.GetType().BaseType.GetMethod("AdvanceFrame", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(v, new object[] { seconds });
}
