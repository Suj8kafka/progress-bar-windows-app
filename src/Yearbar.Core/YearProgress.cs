namespace Yearbar.Core;

public readonly record struct YearProgress(int Year, int DayOfYear, int DaysRemaining, double Fraction);
