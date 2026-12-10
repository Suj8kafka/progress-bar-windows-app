using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using Yearbar.Core;

namespace Yearbar;

public partial class PreferencesWindow : Window
{
    private StartupOption _startup;
    private bool _saving;

    internal PreferencesWindow(YearbarPreferences preferences)
    {
        InitializeComponent();
        Preferences = preferences;
        ThemeBox.ItemsSource = Enum.GetValues<WidgetTheme>();
        ThemeBox.SelectedItem = preferences.Theme;
        AccentBox.ItemsSource = Enum.GetValues<WidgetAccent>();
        AccentBox.SelectedItem = preferences.Accent;
        PrecisionBox.ItemsSource = Enumerable.Range(0, YearbarPreferences.MaximumPrecision + 1);
        PrecisionBox.SelectedItem = preferences.Precision;
        TopmostBox.IsChecked = preferences.AlwaysOnTop;
        RemainingDaysBox.IsChecked = preferences.ShowRemainingDays;
        NearTaskbarBox.IsChecked = preferences.NearTaskbar;
        CompactStripBox.IsChecked = preferences.CompactStrip;
        LiveUpdatesBox.IsChecked = preferences.LiveUpdates;
        TaskbarProgressBox.IsChecked = preferences.ShowTaskbarProgress;
        Loaded += OnLoaded;
    }

    internal YearbarPreferences Preferences { get; private set; }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (_saving)
            e.Cancel = true;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        ThemeBox.Focus();
        StartupOption option = await StartupRegistration.GetAsync();
        if (IsLoaded)
            ShowStartupOption(option);
    }

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        bool requestedStartup = StartupBox.IsChecked == true;
        if (_startup.CanChange && requestedStartup != _startup.Enabled)
        {
            _saving = true;
            SaveButton.IsEnabled = CancelButton.IsEnabled = StartupBox.IsEnabled = false;
            try
            {
                ShowStartupOption(await StartupRegistration.SetEnabledAsync(requestedStartup));
            }
            finally
            {
                _saving = false;
                SaveButton.IsEnabled = CancelButton.IsEnabled = true;
            }

            if (requestedStartup != _startup.Enabled)
                return;
        }

        Preferences = Preferences with
        {
            Theme = (WidgetTheme)ThemeBox.SelectedItem,
            Accent = (WidgetAccent)AccentBox.SelectedItem,
            Precision = (int)PrecisionBox.SelectedItem,
            AlwaysOnTop = TopmostBox.IsChecked == true,
            ShowRemainingDays = RemainingDaysBox.IsChecked == true,
            NearTaskbar = NearTaskbarBox.IsChecked == true,
            CompactStrip = CompactStripBox.IsChecked == true,
            LiveUpdates = LiveUpdatesBox.IsChecked == true,
            ShowTaskbarProgress = TaskbarProgressBox.IsChecked == true
        };
        DialogResult = true;
    }

    private void ShowStartupOption(StartupOption option)
    {
        _startup = option;
        StartupBox.IsChecked = option.Enabled;
        StartupBox.IsEnabled = option.CanChange;
        StartupExplanation.Text = option.Explanation;
        StartupExplanation.Visibility = option.Explanation.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }
}
