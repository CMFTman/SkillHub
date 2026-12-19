using System.Threading;
using Microsoft.Win32;
using static StyleKit;
public partial class Library
{
    partial void TraySettings(StackPanel b)
    {
        const string key = @"Software\Microsoft\Windows\CurrentVersion\Run";

        bool active = false, available = true;
        try { using var run = Registry.CurrentUser.OpenSubKey(key); active = run?.GetValue("SkillHub") != null; }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException) { available = false; }
        void Update()
        {
            b.Children.Clear();
            var row = Bar(Row(Icon("power", 18), T("   登录 Windows 时启动并收起到托盘", 15)), SwitchMark(active));
            var button = Btn(row, () =>
            {
                using var k = Registry.CurrentUser.CreateSubKey(key);
                if (!active) k.SetValue("SkillHub", "\"" + Environment.ProcessPath + "\" --tray"); else k.DeleteValue("SkillHub", false);
                active = !active; Update();
            }, available ? "更改后立即生效" : "没有访问启动设置的权限");
            button.IsEnabled = available; if (!available) button.Opacity = .55; b.Children.Add(button);
        }
        Update();
    }
    public bool FirstHide() { if (!state.First) return false; state.First = false; Save(); return true; }
}
public class Shell
{
    public static int CheckInstallation()
    {
        try
        {
            var app = Application.Current ?? new Application();
            var demo = new Library(new Store(Directory.CreateTempSubdirectory("SkillHubCheck").FullName));
            demo.Apply(Scanner.Scan([], []));
            var view = (FrameworkElement)demo.Content;
            view.Measure(new Size(1100, 700)); view.Arrange(new Rect(0, 0, 1100, 700));
            return Reader.Render("# Offline").Blocks.Count == 1 ? 0 : 2;
        }
        catch { return 3; }
    }
    public static bool ShouldHide(bool quitting) => !quitting;
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Contains("--verify")) { Environment.ExitCode = CheckInstallation(); return; }
        using var running = new Mutex(false, @"Local\SkillHubDesktop_Running");
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SkillHub_show_1", out bool first);
        if (!first) { signal.Set(); return; }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (_, e) => { MessageBox.Show(e.Exception.Message, "Skill Hub"); e.Handled = true; };
        var win = new Library(new Store(Library.DataDir));
        bool quit = false;
        void Show() { win.Show(); if (win.WindowState == WindowState.Minimized) win.WindowState = WindowState.Normal; win.Activate(); }
        using var menu = new Forms.ContextMenuStrip();
        using var tray = new Forms.NotifyIcon { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath), Text = "Skill Hub", ContextMenuStrip = menu, Visible = true };
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) Show(); };
        menu.Items.Add("打开 Skill Hub", null, (_, _) => Show());
        menu.Items.Add("重新扫描", null, (_, _) => win.Refresh());
        menu.Items.Add("设置", null, (_, _) => { Show(); win.Settings(); });
        menu.Items.Add("退出", null, (_, _) => { quit = true; win.Stop(); tray.Visible = false; app.Shutdown(); });
        app.SessionEnding += (_, _) => { quit = true; win.Stop(); };
        win.Closing += (_, e) => { if (!ShouldHide(quit)) return; e.Cancel = true; win.Hide(); if (win.FirstHide()) tray.ShowBalloonTip(3500, "Skill Hub", "已收起到托盘。右键图标可退出。", Forms.ToolTipIcon.Info); };
        var listener = ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => app.Dispatcher.BeginInvoke(Show), null, -1, false);
        if (!args.Contains("--tray")) Show();
        app.Dispatcher.BeginInvoke(win.Start);
        app.Run(); listener.Unregister(null);
    }
}


