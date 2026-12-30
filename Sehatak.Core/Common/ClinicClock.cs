namespace Sehatak.Core.Common;

/// <summary>
/// Clinic time. Dates and working hours are Cairo time, while timestamps are stored in UTC.
/// </summary>
public static class ClinicClock
{
    public const string TimeZoneId = "Africa/Cairo";

    private static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    /// <summary>The moment a Cairo day begins, in UTC.</summary>
    public static DateTime StartUtc(DateOnly date)
    {
        var start = date.ToDateTime(TimeOnly.MinValue);
        // The clocks go forward at midnight, so on that day the first hour doesn't exist
        return TimeZoneInfo.ConvertTimeToUtc(Cairo.IsInvalidTime(start) ? start.AddHours(1) : start, Cairo);
    }

    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Cairo);

    public static DateOnly Today => DateOnly.FromDateTime(Now);

    /// <summary>The day number that working days use. .NET weeks start on Sunday (0), ours on Saturday (0).</summary>
    public static int DayOfWeek(DateOnly date) => ((int)date.DayOfWeek + 1) % 7;

    /// <summary>The moment the current Cairo month began, in UTC.</summary>
    public static DateTime MonthStartUtc
    {
        get
        {
            var today = Today;
            return StartUtc(new DateOnly(today.Year, today.Month, 1));
        }
    }
}
