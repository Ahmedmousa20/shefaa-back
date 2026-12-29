namespace Sehatak.Core.Enums;

public enum WhatsAppMessageType
{
    Confirmation = 0,
    Reminder = 1,
    FollowUp = 2,
    Custom = 3,
    /// <summary>The booking waits for the clinic's approval.</summary>
    Received = 4
}
