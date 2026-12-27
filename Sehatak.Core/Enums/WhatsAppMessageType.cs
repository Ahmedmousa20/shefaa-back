namespace Sehatak.Core.Enums;

public enum WhatsAppMessageType
{
    Confirmation = 0,
    /// <summary>One day before.</summary>
    Reminder = 1,
    FollowUp = 2,
    Custom = 3,
    /// <summary>Two hours before.</summary>
    ReminderSoon = 4
}
