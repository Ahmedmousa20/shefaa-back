using System.ComponentModel.DataAnnotations;

namespace Sehatak.Core.Models;

public class BookingSettingsModel
{
    /// <summary>True confirms online bookings at once, false leaves them pending until the clinic approves.</summary>
    public bool AutoConfirmOnline { get; set; }

    /// <summary>How many days ahead a patient can book online.</summary>
    [Range(1, 90)]
    public int BookingWindowDays { get; set; } = 14;
}
