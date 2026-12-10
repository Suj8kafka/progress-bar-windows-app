using System;
using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using Yearbar.Core;

namespace Yearbar;

public partial class App : Application
{
    public const string DisplayName = "Progress Bar of the Year";
    public const string PreferencesTitle = DisplayName + " Preferences";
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

        var store = new PreferencesStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Yearbar"));
        YearbarPreferences preferences = store.Load();
        ApplyTheme(preferences.Theme);
        SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;

        var window = new MainWindow(store, preferences);
        MainWindow = window;
        Action openPreferences = () => ShowPreferences(window);
        window.PreferencesRequested += openPreferences;
        _tray = new TrayIcon(window, openPreferences, () => ShowAbout(window), ExitFromTray);
        window.ProgressUpdated += _tray.Update;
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
            SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
            if (MainWindow is MainWindow window && _tray is not null)
                window.ProgressUpdated -= _tray.Update;
            _tray?.Dispose();
        }
        finally
        {
            _instance?.Dispose();
            base.OnExit(e);
        }
    }

    private void ShowPreferences(MainWindow window)
    {
        var dialog = new PreferencesWindow(window.Preferences);
        if (window.IsWidgetShown)
        {
            dialog.Owner = window;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        if (dialog.ShowDialog() != true)
            return;

        ApplyTheme(dialog.Preferences.Theme);
        if (!window.ApplyPreferences(dialog.Preferences))
            MessageBox.Show("Your changes apply until the app exits. Windows could not save the preferences file.",
                PreferencesTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private static void ShowAbout(MainWindow window)
    {
        var version = typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion.Split('+')[0];
        string text = $"{DisplayName} {version}\n\nTrack today, this month, and this year from your Windows desktop.";
        if (window.IsWidgetShown)
            MessageBox.Show(window, text, $"About {DisplayName}", MessageBoxButton.OK, MessageBoxImage.Information);
        else
            MessageBox.Show(text, $"About {DisplayName}", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnSystemParametersChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.HighContrast) && MainWindow is MainWindow window)
        {
            ApplyTheme(window.Preferences.Theme);
            window.RefreshAccent();
        }
    }

#pragma warning disable WPF0001 // WPF's Fluent theme switch is marked experimental in .NET 10.
    private void ApplyTheme(WidgetTheme theme) => ThemeMode = (SystemParameters.HighContrast ? WidgetTheme.System : theme) switch
    {
        WidgetTheme.Light => System.Windows.ThemeMode.Light,
        WidgetTheme.Dark => System.Windows.ThemeMode.Dark,
        _ => System.Windows.ThemeMode.System
    };
#pragma warning restore WPF0001

    private void ExitFromTray()
    {
        if (MainWindow is MainWindow window)
            window.AllowClose = true;

        Shutdown();
    }
}
