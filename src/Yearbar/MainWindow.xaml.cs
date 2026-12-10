using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using Yearbar.Core;

namespace Yearbar;

public partial class MainWindow : Window
{
    private const int WmTimeChange = 0x001E;
    private const int WmSettingChange = 0x001A;
    private const int WmDisplayChange = 0x007E;
    private const int WmPowerBroadcast = 0x0218;
    private const int WmThemeChanged = 0x031A;
    private const int WmDwmColorizationColorChanged = 0x0320;
    private const int PowerResumeAutomatic = 0x0012;
    private const double DefaultCompactHeight = 46;
    private const double MinimumCompactHeight = 40;

    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background);
    private readonly PreferencesStore _store;
    private HwndSource? _source;
    private (Brush Green, Brush Yellow, Brush Red) _compactColors = (Brushes.Transparent, Brushes.Transparent, Brushes.Transparent);
    private long _lastTrayMinute = -1;
    private bool _placementQueued;
    private bool _dragging;

    internal MainWindow(PreferencesStore store, YearbarPreferences preferences)
    {
        _store = store;
        Preferences = preferences;
        InitializeComponent();
        CompactProgressBar.ValueChanged += (_, _) => RefreshCompactColor();
        ApplyWidgetOptions();
        _timer.Tick += OnRefreshTick;
        DpiChanged += (_, _) => QueuePlacement();
        IsVisibleChanged += (_, _) => RefreshProgress(forceTrayUpdate: false);
        StateChanged += (_, _) =>
        {
            RefreshProgress(forceTrayUpdate: false);
            QueuePlacement();
        };
    }

    internal event Action<double, string>? ProgressUpdated;
    internal event Action? PreferencesRequested;
    internal bool AllowClose { get; set; }
    internal bool IsWidgetShown => IsVisible && WindowState != WindowState.Minimized;
    internal YearbarPreferences Preferences { get; private set; }

    internal bool ApplyPreferences(YearbarPreferences preferences)
    {
        // A display change may have recovered the position while the dialog was open.
        Preferences = preferences with { Location = Preferences.Location };
        if (!Preferences.ShowTaskbarProgress && WindowState == WindowState.Minimized)
            Hide();

        ApplyWidgetOptions();
        if (Preferences.ShowTaskbarProgress && !IsVisible)
        {
            WindowState = WindowState.Minimized;
            ShowActivated = false;
            Show();
            ShowActivated = true;
        }

        RefreshProgress();
        QueuePlacement();
        return _store.Save(Preferences);
    }

    internal void ResetPosition()
    {
        Preferences = Preferences with { Location = null };
        SavePosition();
        QueuePlacement();
    }

    internal void ShowWidget()
    {
        Show();
        WindowState = WindowState.Normal;
        RefreshProgress();
        QueuePlacement();
        Activate();
    }

    internal void HideWidget()
    {
        if (Preferences.ShowTaskbarProgress)
            WindowState = WindowState.Minimized;
        else
            Hide();
    }

    internal void RefreshAccent()
    {
        if (Preferences.CompactStrip)
            RefreshCompactAppearance();
        if (SystemParameters.HighContrast || Preferences.Accent == WidgetAccent.System)
        {
            YearProgressBar.SetResourceReference(ForegroundProperty, SystemParameters.HighContrast
                ? SystemColors.HighlightBrushKey : "AccentFillColorDefaultBrush");
            return;
        }

        bool dark = UsesDarkBackground();
        int rgb = Preferences.Accent switch
        {
            WidgetAccent.Blue => dark ? 0x79BFFF : 0x1565B3,
            WidgetAccent.Teal => dark ? 0x55D6C0 : 0x08766A,
            WidgetAccent.Violet => dark ? 0xC8A7FF : 0x6C43AA,
            WidgetAccent.Orange => dark ? 0xFFC38B : 0xA44714,
            WidgetAccent.Rose => dark ? 0xFF9FB9 : 0xA83A62,
            _ => dark ? 0x79BFFF : 0x1565B3
        };
        YearProgressBar.Foreground = CreateBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
    }

    private bool UsesDarkBackground() => TryFindResource("SolidBackgroundFillColorBaseBrush") is SolidColorBrush surface &&
        surface.Color.G < 128;

    private void RefreshCompactAppearance()
    {
        bool highContrast = SystemParameters.HighContrast;
        Color background = highContrast ? SystemColors.WindowColor : TaskbarAppearance.ReadBackground(UsesDarkBackground());
        bool lightText = TaskbarAppearance.Luminance(background) <= 0.179;
        Color foreground = highContrast ? SystemColors.WindowTextColor : lightText ? Colors.White : Colors.Black;
        Color secondary = highContrast ? foreground : ReadableColor(TaskbarAppearance.Mix(background, foreground, 0.75));
        Color track = highContrast ? background : TaskbarAppearance.Mix(background, foreground, 0.10);
        Color trackEdge = highContrast ? foreground : TaskbarAppearance.Mix(background, foreground, 0.30);

        WidgetFrame.Background = CreateBrush(background);
        CompactSurface.Resources["StripForegroundBrush"] = CreateBrush(foreground);
        CompactSurface.Resources["StripSecondaryBrush"] = CreateBrush(secondary);
        CompactSurface.Resources["StripTrackBrush"] = CreateBrush(track);
        CompactSurface.Resources["StripDividerBrush"] = CreateBrush(trackEdge);
        _compactColors = (ProgressBrush("Green"), ProgressBrush("Yellow"), ProgressBrush("Red"));
        RefreshCompactColor();

        Color ReadableColor(Color color) => TaskbarAppearance.ReadableText(background, color, foreground);
        Brush ProgressBrush(string band)
        {
            if (highContrast)
                return SystemColors.WindowTextBrush;
            var brush = (SolidColorBrush)FindResource($"Compact{band}{(lightText ? "Dark" : "Light")}");
            Color readable = ReadableColor(brush.Color);
            return readable == brush.Color ? brush : CreateBrush(readable);
        }
    }

    private void RefreshCompactColor()
    {
        if (!Preferences.CompactStrip)
            return;

        CompactProgressBar.Foreground = CompactProgressBar.Value switch
        {
            > 75 => _compactColors.Red,
            > 50 => _compactColors.Yellow,
            _ => _compactColors.Green
        };
    }

    private static SolidColorBrush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _source = (HwndSource)PresentationSource.FromVisual(this);
        _source.AddHook(ProcessWindowMessage);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (!AllowClose)
        {
            e.Cancel = true;
            HideWidget();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        _timer.Tick -= OnRefreshTick;
        if (_source is { IsDisposed: false })
            _source.RemoveHook(ProcessWindowMessage);
        _source = null;
        base.OnClosed(e);
    }

    private void RefreshProgress(bool forceTrayUpdate = true)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        CalendarProgress progress = YearProgressCalculator.CalculateCalendar(now, TimeZoneInfo.Local);
        YearProgress year = progress.Year;
        CultureInfo culture = CultureInfo.CurrentCulture;
        bool live = Preferences.LiveUpdates;
        string yearPercentage = FormatPercentage(year.Fraction, live ? 6 : Preferences.Precision, culture);
        string yearNumber = year.Year.ToString(culture);

        PercentageText.Text = yearPercentage;
        YearText.Text = $"of {yearNumber} elapsed";
        DayPercentageText.Text = FormatPercentage(progress.DayFraction, live ? 4 : Preferences.Precision, culture);
        MonthPercentageText.Text = FormatPercentage(progress.MonthFraction, live ? 5 : Preferences.Precision, culture);
        DayText.Text = year.DayOfYear.ToString(culture);
        DaysRemainingText.Text = year.DaysRemaining.ToString(culture);
        YearProgressBar.Value = year.Fraction * 100;
        if (Preferences.ShowTaskbarProgress)
        {
            TaskbarItemInfo.ProgressValue = year.Fraction;
            TaskbarItemInfo.Description = $"{yearPercentage} of {yearNumber} elapsed";
        }

        // The notification area only needs a minute update, even during live display.
        long currentMinute = now.UtcTicks / TimeSpan.TicksPerMinute;
        if (forceTrayUpdate || currentMinute != _lastTrayMinute)
        {
            _lastTrayMinute = currentMinute;
            string trayPercentage = FormatPercentage(year.Fraction, Preferences.Precision, culture);
            ProgressUpdated?.Invoke(year.Fraction, $"{App.DisplayName} · {trayPercentage} of {yearNumber}");
        }

        // Sample the clock on each tick and align the next tick to the selected wall-clock boundary.
        long interval = live && (IsWidgetShown || Preferences.ShowTaskbarProgress)
            ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute;
        _timer.Stop();
        _timer.Interval = TimeSpan.FromTicks(interval - now.UtcTicks % interval);
        _timer.Start();
    }

    private static string FormatPercentage(double fraction, int precision, CultureInfo culture) =>
        fraction.ToString($"P{precision}", culture);

    private IntPtr ProcessWindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message is WmTimeChange or WmSettingChange ||
            message == WmPowerBroadcast && wParam == PowerResumeAutomatic)
        {
            TimeZoneInfo.ClearCachedData();
            RefreshProgress();
        }

        if (message is WmSettingChange or WmThemeChanged or WmDwmColorizationColorChanged)
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, RefreshAccent);

        if (message is WmDisplayChange or WmSettingChange ||
            message == WmPowerBroadcast && wParam == PowerResumeAutomatic)
            QueuePlacement();

        return IntPtr.Zero;
    }

    private void OnRefreshTick(object? sender, EventArgs e) => RefreshProgress(forceTrayUpdate: false);

    private void OnHideClick(object sender, RoutedEventArgs e) => HideWidget();

    private void OnPreferencesClick(object sender, RoutedEventArgs e) => PreferencesRequested?.Invoke();

    private void OnDragSurfaceMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed || _source is null)
            return;

        _dragging = true;
        try
        {
            DragMove();
        }
        finally
        {
            _dragging = false;
        }

        if (_source is { IsDisposed: false } source)
        {
            var bounds = DesktopPlacement.GetBounds(source.Handle);
            if (!bounds.IsEmpty)
            {
                var display = DesktopPlacement.GetDisplay(source.Handle);
                var location = Preferences.CompactStrip
                    ? new WidgetLocation(display.Name, Preferences.Location?.Horizontal ?? 0.5, Preferences.Location?.Vertical ?? 0.5)
                    : WidgetPlacement.Capture(display, bounds);
                Preferences = Preferences with { Location = location };
                SavePosition();
                QueuePlacement();
            }
        }
    }

    private void ApplyWidgetOptions()
    {
        bool compact = Preferences.CompactStrip;
        Topmost = compact || Preferences.AlwaysOnTop;
        Width = compact ? 350 : 340;
        WidgetFrame.BorderThickness = new Thickness(compact ? 0 : 1);
        WidgetFrame.CornerRadius = new CornerRadius(compact ? 0 : 12);
        if (compact && SizeToContent != SizeToContent.Manual)
        {
            SizeToContent = SizeToContent.Manual;
            Height = DefaultCompactHeight;
        }
        else if (!compact)
        {
            SizeToContent = SizeToContent.Height;
            Height = double.NaN;
            WidgetFrame.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "SolidBackgroundFillColorBaseBrush");
        }
        CompactSurface.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
        FullSurface.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        ResizeMode = Preferences.ShowTaskbarProgress ? ResizeMode.CanMinimize : ResizeMode.NoResize;
        ShowInTaskbar = Preferences.ShowTaskbarProgress;
        TaskbarItemInfo.ProgressState = Preferences.ShowTaskbarProgress ? TaskbarItemProgressState.Normal : TaskbarItemProgressState.None;
        RemainingDaysPanel.Visibility = Preferences.ShowRemainingDays ? Visibility.Visible : Visibility.Collapsed;
        RefreshAccent();
    }

    private void SavePosition()
    {
        if (!_store.Save(Preferences))
            Trace.TraceWarning("Could not save the Yearbar position.");
    }

    private void QueuePlacement()
    {
        if (_placementQueued || _dragging || !IsWidgetShown)
            return;

        _placementQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            _placementQueued = false;
            if (!_dragging && IsWidgetShown && _source is { IsDisposed: false } source)
                PlaceWidget(source.Handle);
        });
    }

    private void PlaceWidget(nint window)
    {
        DisplayArea[] displays = DesktopPlacement.GetDisplays();
        if (displays.Length == 0)
            return;

        DisplayArea display = WidgetPlacement.SelectDisplay(displays, Preferences.Location);
        if (DesktopPlacement.GetDisplay(window).Name != display.Name)
        {
            // Enter the target monitor first so WPF measures the widget at that monitor's DPI.
            var work = display.WorkArea;
            DesktopPlacement.Move(window, new System.Drawing.Point(work.Left + work.Width / 4, work.Top + work.Height / 4));
        }

        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        MaxWidth = Math.Max(1, display.WorkArea.Width / dpi.DpiScaleX);
        MaxHeight = Math.Max(1, display.WorkArea.Height / dpi.DpiScaleY);
        if (Preferences.CompactStrip)
        {
            double taskbarHeight = DesktopPlacement.GetTaskbarThickness(display) / dpi.DpiScaleY;
            double height = taskbarHeight >= 32 ? Math.Max(MinimumCompactHeight, taskbarHeight) : DefaultCompactHeight;
            Height = Math.Min(MaxHeight, height);
        }
        UpdateLayout();
        var size = DesktopPlacement.GetBounds(window).Size;
        var position = WidgetPlacement.Restore(display, size, Preferences.Location, Preferences.NearTaskbar,
            (int)Math.Round((Preferences.CompactStrip ? 2 : 12) * dpi.DpiScaleX), atTaskbarStart: Preferences.CompactStrip);
        DesktopPlacement.Move(window, position);
    }
}
