namespace Sehatak.Core.Enums;

/// <summary>The values of the status column of a WhatsApp message. They are Meta's own words.</summary>
public static class WhatsAppMessageStatus
{
    public const string Pending = "pending";
    /// <summary>Meta accepted the message. It doesn't mean that it reached the phone.</summary>
    public const string Sent = "sent";
    public const string Delivered = "delivered";
    public const string Read = "read";
    public const string Failed = "failed";
}
