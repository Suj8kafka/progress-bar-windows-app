using System.Threading;
using System.Windows;

namespace Yearbar;

public partial class App : Application
{
    private const string InstanceName = @"Local\Yearbar.5749db1b-2114-4223-b39a-ebf2999c76e9";
    private Mutex? _instance;
    private TrayIcon? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instance = new Mutex(initiallyOwned: false, InstanceName, out bool firstInstance);
        if (!firstInstance)
        {
            Shutdown();
            return;
        }

        var window = new MainWindow();
        MainWindow = window;
        _tray = new TrayIcon(window, ExitFromTray);
        window.ShowWidget();
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        if (!e.Cancel && MainWindow is MainWindow window)
            window.AllowClose = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _tray?.Dispose();
        }
        finally
        {
            _instance?.Dispose();
            base.OnExit(e);
        }
    }

    private void ExitFromTray()
    {
        if (MainWindow is MainWindow window)
            window.AllowClose = true;

        Shutdown();
    }
}
