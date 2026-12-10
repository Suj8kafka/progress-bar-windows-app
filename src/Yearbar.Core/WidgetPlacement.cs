using System.Drawing;
using System.Text.Json.Serialization;

namespace Yearbar.Core;

public sealed record WidgetLocation(string Monitor, double Horizontal, double Vertical)
{
    [JsonIgnore]
    public bool IsValid => !string.IsNullOrWhiteSpace(Monitor) && Horizontal is >= 0 and <= 1 && Vertical is >= 0 and <= 1;
}

public sealed record DisplayArea(string Name, Rectangle Bounds, Rectangle WorkArea, bool IsPrimary);

public static class WidgetPlacement
{
    public static DisplayArea SelectDisplay(IReadOnlyList<DisplayArea> displays, WidgetLocation? location) =>
        displays.FirstOrDefault(display => string.Equals(display.Name, location?.Monitor, StringComparison.OrdinalIgnoreCase))
        ?? displays.FirstOrDefault(display => display.IsPrimary) ?? displays[0];

    public static WidgetLocation Capture(DisplayArea display, Rectangle widget)
    {
        Rectangle work = display.WorkArea;
        int roomX = Math.Max(0, work.Width - widget.Width);
        int roomY = Math.Max(0, work.Height - widget.Height);
        return new WidgetLocation(display.Name,
            roomX == 0 ? 0 : Math.Clamp((double)(widget.Left - work.Left) / roomX, 0, 1),
            roomY == 0 ? 0 : Math.Clamp((double)(widget.Top - work.Top) / roomY, 0, 1));
    }

    public static Point Restore(DisplayArea display, Size widget, WidgetLocation? location, bool nearTaskbar, int gap,
        bool atTaskbarStart = false)
    {
        Rectangle work = display.WorkArea;
        int roomX = Math.Max(0, work.Width - widget.Width);
        int roomY = Math.Max(0, work.Height - widget.Height);
        if (nearTaskbar || atTaskbarStart)
        {
            Rectangle bounds = display.Bounds;
            int top = work.Top - bounds.Top;
            int left = work.Left - bounds.Left;
            int bottom = bounds.Bottom - work.Bottom;
            int right = bounds.Right - work.Right;
            int largestInset = Math.Max(Math.Max(top, bottom), Math.Max(left, right));
            bool alignLeft = left > 0 && left == largestInset;
            bool alignTop = top > 0 && top == largestInset;
            if (atTaskbarStart)
            {
                bool verticalTaskbar = Math.Max(left, right) > Math.Max(top, bottom);
                alignLeft = !verticalTaskbar || left >= right;
                alignTop = verticalTaskbar || alignTop;
            }

            int insetX = Math.Clamp(gap, 0, roomX);
            int insetY = Math.Clamp(gap, 0, roomY);
            return new Point(work.Left + (alignLeft ? insetX : roomX - insetX),
                work.Top + (alignTop ? insetY : roomY - insetY));
        }

        bool hasLocation = location is { IsValid: true } &&
            string.Equals(location.Monitor, display.Name, StringComparison.OrdinalIgnoreCase);
        double horizontal = hasLocation ? location!.Horizontal : 0.5;
        double vertical = hasLocation ? location!.Vertical : 0.5;
        return new Point(work.Left + (int)Math.Round(roomX * horizontal), work.Top + (int)Math.Round(roomY * vertical));
    }
}
