using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>
/// A text that Meta has to approve before the clinic can send it. Each clinic has its own approvals, on its own
/// account. Meta refuses two templates with the same wording there, so rules that use the same text share one row.
/// </summary>
[Table("whatsapp_templates")]
public class WhatsAppTemplate : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    /// <summary>Made from the wording, so the same text always has the same name.</summary>
    [MaxLength(100)]
    [Column("name")]
    public string Name { get; set; } = null!;

    /// <summary>The text as Meta gets it, with {{1}}, {{2}} in place of the variables.</summary>
    [Column("body")]
    public string Body { get; set; } = null!;

    /// <summary>An example of each variable in order, one on each line.</summary>
    [Column("examples")]
    public string Examples { get; set; } = string.Empty;

    [Column("status")]
    public int Status { get; set; }

    [MaxLength(200)]
    [Column("rejection_reason")]
    public string? RejectionReason { get; set; }

    [Column("last_checked_at")]
    public DateTime? LastCheckedAt { get; set; }

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
