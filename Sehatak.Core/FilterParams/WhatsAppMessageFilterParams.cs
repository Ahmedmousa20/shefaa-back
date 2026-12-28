using Sehatak.Core.Enums;

namespace Sehatak.Core.FilterParams;

public class WhatsAppMessageFilterParams : BaseFilterParams
{
    public WhatsAppMessageType? MessageType { get; set; }

    /// <summary>One of <see cref="WhatsAppMessageStatus"/>.</summary>
    public string? Status { get; set; }
}
