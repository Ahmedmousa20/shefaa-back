using System.ComponentModel.DataAnnotations;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

/// <summary>The clinic's number, and what the page needs to link one.</summary>
public class WhatsAppAccountModel
{
    /// <summary>False until the platform's own app at Meta is set up. Nobody can link a number before that.</summary>
    public bool IsAvailable { get; set; }
    /// <summary>False when Meta doesn't report back yet, so nobody knows which messages arrived or were read.</summary>
    public bool TracksDelivery { get; set; }

    // Public ids that open Meta's window in the browser
    public string? AppId { get; set; }
    public string? ConfigurationId { get; set; }
    public string? ApiVersion { get; set; }

    /// <summary>Null when the clinic has no number yet.</summary>
    public string? DisplayNumber { get; set; }
    public string? VerifiedName { get; set; }
    public DateTime? ConnectedAt { get; set; }
    public DateTime? TokenExpiresAt { get; set; }
    public WhatsAppAccountProblem? Problem { get; set; }
}

/// <summary>What Meta's window gives to the browser at its end.</summary>
public class ConnectWhatsAppModel
{
    [Required, MaxLength(2000)]
    public string Code { get; set; } = null!;

    [Required, RegularExpression("^[0-9]{5,30}$")]
    public string BusinessAccountId { get; set; } = null!;

    /// <summary>Missing when the number stays on the WhatsApp Business app too.</summary>
    [RegularExpression("^[0-9]{5,30}$")]
    public string? PhoneNumberId { get; set; }
}
