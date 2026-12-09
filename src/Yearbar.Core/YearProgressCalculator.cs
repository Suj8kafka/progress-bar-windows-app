namespace Yearbar.Core;

public static class YearProgressCalculator
{
    public static YearProgress Calculate(DateTimeOffset instant, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        DateTime localDate = TimeZoneInfo.ConvertTime(instant, timeZone).Date;
        return CalculateYear(instant.UtcTicks, localDate, timeZone);
    }

    public static CalendarProgress CalculateCalendar(DateTimeOffset instant, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        DateTime localDate = TimeZoneInfo.ConvertTime(instant, timeZone).Date;
        var monthStart = new DateTime(localDate.Year, localDate.Month, 1);
        int daysInMonth = DateTime.DaysInMonth(localDate.Year, localDate.Month);

        return new CalendarProgress(
            CalculateYear(instant.UtcTicks, localDate, timeZone),
            CalculateFraction(instant.UtcTicks, monthStart, daysInMonth, timeZone),
            CalculateFraction(instant.UtcTicks, localDate, 1, timeZone));
    }

    private static YearProgress CalculateYear(long instantTicks, DateTime localDate, TimeZoneInfo timeZone)
    {
        int daysInYear = DateTime.IsLeapYear(localDate.Year) ? 366 : 365;
        var start = new DateTime(localDate.Year, 1, 1);
        double fraction = CalculateFraction(instantTicks, start, daysInYear, timeZone);
        return new YearProgress(localDate.Year, localDate.DayOfYear, daysInYear - localDate.DayOfYear, fraction);
    }

    private static double CalculateFraction(long instantTicks, DateTime start, int days, TimeZoneInfo timeZone)
    {
        long startTicks = GetStartUtcTicks(start, timeZone);
        long localEndTicks = start.Ticks + days * TimeSpan.TicksPerDay;
        long endTicks = localEndTicks <= DateTime.MaxValue.Ticks
            ? GetStartUtcTicks(new DateTime(localEndTicks), timeZone)
            : localEndTicks - timeZone.GetUtcOffset(DateTime.MaxValue).Ticks;

        double fraction = (double)(instantTicks - startTicks) / (endTicks - startTicks);
        return Math.Clamp(fraction, 0, 1);
    }

    private static long GetStartUtcTicks(DateTime localMidnight, TimeZoneInfo timeZone)
    {
        // The larger offset selects the first occurrence of a repeated midnight.
        TimeSpan offset = timeZone.IsAmbiguousTime(localMidnight)
            ? timeZone.GetAmbiguousTimeOffsets(localMidnight).Max()
            : timeZone.GetUtcOffset(localMidnight);
        long candidate = localMidnight.Ticks - offset.Ticks;
        if (candidate < DateTime.MinValue.Ticks || GetLocalTicks(candidate, timeZone) == localMidnight.Ticks)
            return candidate;

        // If a forward offset change skips midnight, search UTC for the first instant of the local date.
        const long maximumOffset = 14 * TimeSpan.TicksPerHour;
        long lower = Math.Max(DateTime.MinValue.Ticks, localMidnight.Ticks - maximumOffset);
        long upper = localMidnight.Ticks + maximumOffset;
        while (lower < upper)
        {
            long midpoint = lower + (upper - lower) / 2;
            if (GetLocalTicks(midpoint, timeZone) < localMidnight.Ticks)
                lower = midpoint + 1;
            else
                upper = midpoint;
        }

        return lower;
    }

    private static long GetLocalTicks(long utcTicks, TimeZoneInfo timeZone) =>
        utcTicks + timeZone.GetUtcOffset(new DateTimeOffset(utcTicks, TimeSpan.Zero)).Ticks;
}
