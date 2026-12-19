using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.IO;
static class SettingsChecks
{
    public static void Run(Library win)
    {
        var create = typeof(Library).GetMethod("SettingsWindow", BindingFlags.Instance | BindingFlags.NonPublic);
        if (create == null) throw new Exception("missing themed settings");
        var dialog = (Window)create.Invoke(win, null);
        if (System.Windows.Shell.WindowChrome.GetWindowChrome(dialog) == null) throw new Exception("missing chrome");
        var view = (FrameworkElement)dialog.Content;
        var size = new Size(dialog.Width, dialog.Height);
        view.Measure(size); view.Arrange(new Rect(size)); view.UpdateLayout();
        var bmp = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32); bmp.Render(view);
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp)); using var fs = File.Create("../settings.png"); png.Save(fs);
        dialog.Close(); Console.WriteLine("PASS themed settings");
    }
}
