using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Yearbar.Core;

namespace Yearbar;

public partial class MainWindow : Window
{
    private const int WmTimeChange = 0x001E;
    private const int WmSettingChange = 0x001A;
    private const int WmPowerBroadcast = 0x0218;
    private const int PowerResumeAutomatic = 0x0012;

    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background);
    private HwndSource? _source;

    public MainWindow()
    {
        InitializeComponent();
        Precision = PrecisionSettings.Load();
        _timer.Tick += OnMinuteTick;
    }

    internal bool AllowClose { get; set; }
    internal int Precision { get; private set; }

    internal void SetPrecision(int precision)
    {
        if (precision == Precision)
            return;

        Precision = precision;
        PrecisionSettings.Save(precision);
        RefreshProgress();
    }

    internal void ShowWidget()
    {
        RefreshProgress();
        Show();
        Activate();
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
            Hide();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        _timer.Tick -= OnMinuteTick;
        if (_source is { IsDisposed: false })
            _source.RemoveHook(ProcessWindowMessage);
        _source = null;
        base.OnClosed(e);
    }

    private void RefreshProgress()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        CalendarProgress progress = YearProgressCalculator.CalculateCalendar(now, TimeZoneInfo.Local);
        YearProgress year = progress.Year;
        CultureInfo culture = CultureInfo.CurrentCulture;
        string percentFormat = $"P{Precision}";

        PercentageText.Text = year.Fraction.ToString(percentFormat, culture);
        YearText.Text = $"of {year.Year.ToString(culture)} elapsed";
        DayPercentageText.Text = progress.DayFraction.ToString(percentFormat, culture);
        MonthPercentageText.Text = progress.MonthFraction.ToString(percentFormat, culture);
        DayText.Text = year.DayOfYear.ToString(culture);
        DaysRemainingText.Text = year.DaysRemaining.ToString(culture);
        YearProgressBar.Value = year.Fraction * 100;

        // Align the next tick to the wall-clock minute, including local midnight.
        _timer.Stop();
        _timer.Interval = TimeSpan.FromTicks(TimeSpan.TicksPerMinute - now.UtcTicks % TimeSpan.TicksPerMinute);
        _timer.Start();
    }

    private IntPtr ProcessWindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message is WmTimeChange or WmSettingChange ||
            message == WmPowerBroadcast && wParam == PowerResumeAutomatic)
        {
            TimeZoneInfo.ClearCachedData();
            RefreshProgress();
        }

        return IntPtr.Zero;
    }

    private void OnMinuteTick(object? sender, EventArgs e) => RefreshProgress();

    private void OnHideClick(object sender, RoutedEventArgs e) => Hide();

    private void OnDragSurfaceMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }
}
