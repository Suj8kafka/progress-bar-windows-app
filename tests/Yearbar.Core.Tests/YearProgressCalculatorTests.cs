using Microsoft.VisualStudio.TestTools.UnitTesting;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace Yearbar.Core.Tests;

[TestClass]
public sealed class YearProgressCalculatorTests
{
    [TestMethod]
    [DataRow(2024, 366)]
    [DataRow(2025, 365)]
    [DataRow(2100, 365)]
    public void UsesFullCalendarYearIncludingTimeOfDay(int year, int daysInYear)
    {
        var instant = new DateTimeOffset(year, 1, 2, 12, 0, 0, TimeSpan.Zero);

        YearProgress progress = YearProgressCalculator.Calculate(instant, TimeZoneInfo.Utc);

        Assert.AreEqual(year, progress.Year);
        Assert.AreEqual(2, progress.DayOfYear);
        Assert.AreEqual(daysInYear - 2, progress.DaysRemaining);
        Assert.AreEqual(1.5 / daysInYear, progress.Fraction, 1e-12);
    }

    [TestMethod]
    public void CountsLeapDayAndCalendarDaysAfterToday()
    {
        var instant = new DateTimeOffset(2024, 2, 29, 0, 0, 0, TimeSpan.Zero);

        YearProgress progress = YearProgressCalculator.Calculate(instant, TimeZoneInfo.Utc);

        Assert.AreEqual(60, progress.DayOfYear);
        Assert.AreEqual(306, progress.DaysRemaining);
        Assert.AreEqual(59d / 366, progress.Fraction, 1e-12);
    }

    [TestMethod]
    [DataRow(2024, 29)]
    [DataRow(2025, 28)]
    public void UsesTheFullLocalDayAndMonth(int year, int daysInMonth)
    {
        var instant = new DateTimeOffset(year, 2, 14, 6, 0, 0, TimeSpan.Zero);

        CalendarProgress progress = YearProgressCalculator.CalculateCalendar(instant, TimeZoneInfo.Utc);

        Assert.AreEqual(0.25, progress.DayFraction, 1e-12);
        Assert.AreEqual(13.25 / daysInMonth, progress.MonthFraction, 1e-12);
        Assert.AreEqual(YearProgressCalculator.Calculate(instant, TimeZoneInfo.Utc), progress.Year);
    }

    [TestMethod]
    [DataRow(1, 0d)]
    [DataRow(2, 1d / 31)]
    public void ResetsDayAtLocalMidnightAndMonthOnItsFirstDay(int day, double expectedMonthFraction)
    {
        var offset = TimeSpan.FromMinutes(345);
        var zone = TimeZoneInfo.CreateCustomTimeZone("Test UTC+05:45", offset, "Test zone", "Test zone");
        var midnight = new DateTimeOffset(2025, 5, day, 0, 0, 0, offset).ToUniversalTime();

        CalendarProgress before = YearProgressCalculator.CalculateCalendar(midnight.AddTicks(-1), zone);
        CalendarProgress after = YearProgressCalculator.CalculateCalendar(midnight, zone);

        Assert.AreEqual(1d, before.DayFraction, 1e-10);
        Assert.AreEqual(0d, after.DayFraction);
        Assert.AreEqual(expectedMonthFraction, after.MonthFraction, 1e-12);
    }

    [TestMethod]
    [DataRow(3, 10, 16, 11, 23, 31 * 24 - 1)]
    [DataRow(11, 3, 17, 13, 25, 30 * 24 + 1)]
    public void UsesActualDayAndMonthLengthsOnDaylightSavingChanges(int month, int day, int utcHour,
        int elapsedDayHours, int dayHours, int monthHours)
    {
        var zone = CreateDaylightZone(TimeSpan.FromHours(-5), TimeSpan.FromHours(1),
            Transition(3, 10, 2), Transition(11, 3, 2));
        var instant = new DateTimeOffset(2024, month, day, utcHour, 0, 0, TimeSpan.Zero);

        CalendarProgress progress = YearProgressCalculator.CalculateCalendar(instant, zone);

        Assert.AreEqual((double)elapsedDayHours / dayHours, progress.DayFraction, 1e-12);
        Assert.AreEqual(((day - 1) * 24d + elapsedDayHours) / monthHours, progress.MonthFraction, 1e-12);
    }

    [TestMethod]
    public void RollsOverAtLocalMidnightWithFractionalUtcOffset()
    {
        var offset = TimeSpan.FromMinutes(345);
        var zone = TimeZoneInfo.CreateCustomTimeZone("Test UTC+05:45", offset, "Test zone", "Test zone");
        var midnight = new DateTimeOffset(2025, 1, 1, 0, 0, 0, offset).ToUniversalTime();

        YearProgress before = YearProgressCalculator.Calculate(midnight.AddTicks(-1), zone);
        YearProgress after = YearProgressCalculator.Calculate(midnight, zone);

        Assert.AreEqual(2024, before.Year);
        Assert.AreEqual(366, before.DayOfYear);
        Assert.AreEqual(0, before.DaysRemaining);
        Assert.IsTrue(before.Fraction < 1);
        Assert.AreEqual(1, before.Fraction, 1e-12);
        Assert.AreEqual(new YearProgress(2025, 1, 364, 0), after);
    }

    [TestMethod]
    [DataRow(3, 10, 6)]
    [DataRow(11, 3, 5)]
    public void AdvancesByActualTimeAcrossDaylightSavingChanges(int month, int day, int utcHour)
    {
        var zone = CreateDaylightZone(TimeSpan.FromHours(-5), TimeSpan.FromHours(1),
            Transition(3, 10, 2), Transition(11, 3, 2));
        var before = new DateTimeOffset(2024, month, day, utcHour, 59, 0, TimeSpan.Zero);

        YearProgress first = YearProgressCalculator.Calculate(before, zone);
        YearProgress second = YearProgressCalculator.Calculate(before.AddMinutes(2), zone);

        Assert.AreEqual(first.DayOfYear, second.DayOfYear);
        Assert.AreEqual(first.DaysRemaining, second.DaysRemaining);
        Assert.AreEqual(2 / TimeSpan.FromDays(366).TotalMinutes, second.Fraction - first.Fraction, 1e-12);
    }

    [TestMethod]
    public void StartsAtFirstValidTimeWhenNewYearMidnightIsSkipped()
    {
        var zone = CreateDaylightZone(TimeSpan.Zero, TimeSpan.FromHours(1),
            Transition(1, 1, 0), Transition(6, 1, 0));
        var firstValid = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

        YearProgress before = YearProgressCalculator.Calculate(firstValid.AddTicks(-1), zone);
        YearProgress after = YearProgressCalculator.Calculate(firstValid, zone);

        Assert.AreEqual(2023, before.Year);
        Assert.AreEqual(1, TimeZoneInfo.ConvertTime(firstValid, zone).Hour);
        Assert.AreEqual(new YearProgress(2024, 1, 365, 0), after);
    }

    [TestMethod]
    public void CountsBothOccurrencesWhenNewYearMidnightRepeats()
    {
        var zone = CreateDaylightZone(TimeSpan.Zero, TimeSpan.FromHours(-1),
            Transition(1, 1, 1), Transition(6, 1, 0));
        var firstMidnight = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var secondMidnight = firstMidnight.AddHours(1);

        YearProgress first = YearProgressCalculator.Calculate(firstMidnight, zone);
        YearProgress second = YearProgressCalculator.Calculate(secondMidnight, zone);

        Assert.AreEqual(0, TimeZoneInfo.ConvertTime(secondMidnight, zone).Hour);
        Assert.AreEqual(new YearProgress(2024, 1, 365, 0), first);
        Assert.AreEqual(1 / TimeSpan.FromDays(366).TotalHours, second.Fraction, 1e-12);
    }

    [TestMethod]
    public void UsesTheNewReadingAfterAClockCorrection()
    {
        var instant = new DateTimeOffset(2024, 12, 31, 18, 0, 0, TimeSpan.Zero);

        YearProgress before = YearProgressCalculator.Calculate(instant, TimeZoneInfo.Utc);
        YearProgress corrected = YearProgressCalculator.Calculate(instant.AddDays(-2), TimeZoneInfo.Utc);

        Assert.AreEqual(364, corrected.DayOfYear);
        Assert.AreEqual(2, corrected.DaysRemaining);
        Assert.AreEqual(2d / 366, before.Fraction - corrected.Fraction, 1e-12);
    }

    [TestMethod]
    public void ChangingTheTimeZoneCanChangeTheLocalDayMonthAndYear()
    {
        var instant = new DateTimeOffset(2025, 1, 1, 1, 0, 0, TimeSpan.Zero);
        var west = TimeZoneInfo.CreateCustomTimeZone("Test UTC-05", TimeSpan.FromHours(-5), "West", "West");

        CalendarProgress utcReading = YearProgressCalculator.CalculateCalendar(instant, TimeZoneInfo.Utc);
        CalendarProgress westReading = YearProgressCalculator.CalculateCalendar(instant, west);

        Assert.AreEqual(2025, utcReading.Year.Year);
        Assert.AreEqual(2024, westReading.Year.Year);
        Assert.AreEqual(366, westReading.Year.DayOfYear);
        Assert.AreEqual(20d / 24, westReading.DayFraction, 1e-12);
        Assert.AreEqual((30 + 20d / 24) / 31, westReading.MonthFraction, 1e-12);
    }

    [TestMethod]
    public void HandlesTheLastRepresentableYear()
    {
        YearProgress progress = YearProgressCalculator.Calculate(DateTimeOffset.MaxValue, TimeZoneInfo.Utc);

        Assert.AreEqual(9999, progress.Year);
        Assert.AreEqual(365, progress.DayOfYear);
        Assert.AreEqual(0, progress.DaysRemaining);
        Assert.IsTrue(progress.Fraction < 1);
    }

    private static TimeZoneInfo CreateDaylightZone(TimeSpan offset, TimeSpan daylightDelta,
        TimeZoneInfo.TransitionTime start, TimeZoneInfo.TransitionTime end)
    {
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(new DateTime(2024, 1, 1),
            new DateTime(2024, 12, 31), daylightDelta, start, end);
        return TimeZoneInfo.CreateCustomTimeZone("Test DST", offset, "Test DST", "Standard", "Daylight", [rule]);
    }

    private static TimeZoneInfo.TransitionTime Transition(int month, int day, int hour) =>
        TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, hour, 0, 0), month, day);
}
