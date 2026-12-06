using Microsoft.Win32;

namespace LayoutFixer;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "LayoutFixer.SingleInstance", out bool first);
        if (!first) return;

        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new TrayApp());
    }
}

internal sealed class TrayApp : ApplicationContext
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string AppName = "LayoutFixer";

    readonly NotifyIcon _tray;
    readonly Watcher _watcher;

    public TrayApp()
    {
        _watcher = new Watcher(AppContext.BaseDirectory);

        var auto = new ToolStripMenuItem("Auto-correct") { Checked = true, CheckOnClick = true };
        auto.CheckedChanged += (_, _) => _watcher.AutoFix = auto.Checked;

        var startup = new ToolStripMenuItem("Start with Windows") { Checked = IsStartupEnabled(), CheckOnClick = true };
        startup.CheckedChanged += (_, _) => SetStartup(startup.Checked);

        var exit = new ToolStripMenuItem("Exit", null, (_, _) => ExitThread());

        var menu = new ContextMenuStrip();
        menu.Items.AddRange(new ToolStripItem[] { auto, startup, new ToolStripSeparator(), exit });

        _tray = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SystemIcons.Application,
            Text = "LayoutFixer - press Pause to flip a word",
            ContextMenuStrip = menu,
            Visible = true
        };

        _ = LoadWordsAsync();
    }

    async Task LoadWordsAsync()
    {
        try
        {
            await Words.LoadAsync(Path.Combine(AppContext.BaseDirectory, "dict"));
        }
        catch (Exception ex)
        {
            _tray.ShowBalloonTip(5000, AppName, "Could not load dictionaries: " + ex.Message, ToolTipIcon.Error);
        }
    }

    protected override void ExitThreadCore()
    {
        _watcher.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        base.ExitThreadCore();
    }

    static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(AppName) != null;
    }

    static void SetStartup(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) key.SetValue(AppName, $"\"{Environment.ProcessPath}\"");
        else key.DeleteValue(AppName, false);
    }
}