namespace Sehatak.Core.Common;

/// <summary>
/// Clinic time. Dates and working hours are Cairo time, while timestamps are stored in UTC.
/// </summary>
public static class ClinicClock
{
    private static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Cairo);

    public static DateOnly Today => DateOnly.FromDateTime(Now);

    /// <summary>The moment the current Cairo month began, in UTC.</summary>
    public static DateTime MonthStartUtc
    {
        get
        {
            var now = Now;
            return TimeZoneInfo.ConvertTimeToUtc(
                new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Unspecified), Cairo);
        }
    }
}
