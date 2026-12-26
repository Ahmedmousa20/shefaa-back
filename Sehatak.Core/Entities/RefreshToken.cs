using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>
/// One sign-in that can be renewed. Only the hash of the token is stored.
/// </summary>
[Table("refresh_tokens")]
public class RefreshToken : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    /// <summary>Set when the sign-in belongs to an assistant of the doctor.</summary>
    [Column("fk_assistant_id")]
    public int? FkAssistantId { get; set; }

    [MaxLength(64)]
    [Column("token_hash")]
    public string TokenHash { get; set; } = null!;

    [Column("expires_at")]
    public DateTime ExpiresAt { get; set; }

    [Column("revoked_at")]
    public DateTime? RevokedAt { get; set; }

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    [ForeignKey("FkAssistantId")]
    public Assistant? Assistant { get; set; }
}
