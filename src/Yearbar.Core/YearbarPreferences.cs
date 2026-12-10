namespace Yearbar.Core;

public enum WidgetTheme { System, Light, Dark }
public enum WidgetAccent { System, Blue, Teal, Violet, Orange, Rose }

public sealed record YearbarPreferences
{
    public const int DefaultPrecision = 2;
    public const int MaximumPrecision = 4;

    public int Precision { get; init; } = DefaultPrecision;
    public WidgetTheme Theme { get; init; }
    public WidgetAccent Accent { get; init; }
    public bool AlwaysOnTop { get; init; }
    public bool ShowRemainingDays { get; init; } = true;
    public bool NearTaskbar { get; init; }
    public bool CompactStrip { get; init; }
    public bool ShowTaskbarProgress { get; init; }
    public bool LiveUpdates { get; init; }
    public WidgetLocation? Location { get; init; }
}
