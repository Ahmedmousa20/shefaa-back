namespace Sehatak.Application.Common;

public static class TimeSlotGenerator
{
    /// <summary>
    /// Generates time slots from start to end at the given interval in minutes.
    /// </summary>
    public static List<TimeOnly> Generate(TimeOnly fromTime, TimeOnly toTime, int intervalMinutes)
    {
        var slots = new List<TimeOnly>();
        var current = fromTime;

        while (current.AddMinutes(intervalMinutes) <= toTime)
        {
            slots.Add(current);
            current = current.AddMinutes(intervalMinutes);
        }

        return slots;
    }
}
