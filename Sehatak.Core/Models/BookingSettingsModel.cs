using System.ComponentModel.DataAnnotations;

namespace Sehatak.Core.Models;

public class BookingSettingsModel : PaymentMethodsModel
{
    /// <summary>True confirms online bookings at once, false leaves them pending until the clinic approves.</summary>
    public bool AutoConfirmOnline { get; set; }

    /// <summary>How many days ahead a patient can book online.</summary>
    [Range(1, 90)]
    public int BookingWindowDays { get; set; } = 14;

    /// <summary>The doctor's own number for a WhatsApp alert on each new booking. Null turns the alert off.</summary>
    [MaxLength(20)]
    public string? NotifyMobile { get; set; }
}

/// <summary>How the clinic takes its fees. At least one stays on.</summary>
public class PaymentMethodsModel
{
    public bool AcceptCash { get; set; } = true;
    public bool AcceptElectronic { get; set; } = true;
}
