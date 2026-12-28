using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>The WhatsApp number that a clinic linked. Its messages go out from it, on the clinic's own account at Meta.</summary>
[Table("whatsapp_accounts")]
public class WhatsAppAccount : TransactionEntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    /// <summary>The account that owns the templates and pays for the messages.</summary>
    [MaxLength(30)]
    [Column("business_account_id")]
    public string BusinessAccountId { get; set; } = null!;

    /// <summary>Meta's id of the number. It isn't the number itself.</summary>
    [MaxLength(30)]
    [Column("phone_number_id")]
    public string PhoneNumberId { get; set; } = null!;

    [MaxLength(30)]
    [Column("display_number")]
    public string DisplayNumber { get; set; } = null!;

    /// <summary>The name that patients see on WhatsApp.</summary>
    [MaxLength(200)]
    [Column("verified_name")]
    public string? VerifiedName { get; set; }

    /// <summary>The key that sends for this clinic, encrypted.</summary>
    [Column("access_token")]
    public string AccessToken { get; set; } = null!;

    [Column("token_expires_at")]
    public DateTime? TokenExpiresAt { get; set; }

    /// <summary>What stops the messages, as Meta last said. Null when nothing does.</summary>
    [Column("problem")]
    public int? Problem { get; set; } // 0=Link, 1=Payment, 2=Restricted

    [Column("connected_at")]
    public DateTime ConnectedAt { get; set; }

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
