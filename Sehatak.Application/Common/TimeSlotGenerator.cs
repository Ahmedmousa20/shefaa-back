namespace Sehatak.Application.Common;

public static class TimeSlotGenerator
{
    private const int MinutesPerDay = 24 * 60;

    /// <summary>
    /// Start times of back-to-back visits between two times. An end of 00:00 means midnight.
    /// </summary>
    public static List<TimeOnly> Generate(TimeOnly fromTime, TimeOnly toTime, int durationMinutes)
    {
        var slots = new List<TimeOnly>();
        if (durationMinutes <= 0) return slots;

        // Counted in minutes, because TimeOnly wraps around at midnight and would never pass the end
        var end = EndMinute(toTime);
        for (var minute = StartMinute(fromTime); minute + durationMinutes <= end; minute += durationMinutes)
            slots.Add(TimeOnly.MinValue.AddMinutes(minute));

        return slots;
    }

    public static bool Overlaps(TimeOnly start, int duration, TimeOnly otherStart, int otherDuration) =>
        StartMinute(start) < StartMinute(otherStart) + otherDuration
        && StartMinute(otherStart) < StartMinute(start) + duration;

    public static int StartMinute(TimeOnly time) => time.Hour * 60 + time.Minute;

    public static int EndMinute(TimeOnly time) => time == TimeOnly.MinValue ? MinutesPerDay : StartMinute(time);
}
