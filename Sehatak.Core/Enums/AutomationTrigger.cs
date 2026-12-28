namespace Sehatak.Core.Enums;

public enum AutomationTrigger
{
    /// <summary>A booking that waits for the clinic's approval.</summary>
    BookingReceived = 0,
    BookingConfirmed = 1,
    BeforeAppointment = 2,
    AfterVisit = 3
}
