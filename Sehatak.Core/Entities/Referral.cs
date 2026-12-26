using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("referrals")]
public class Referral : EntityBase
{
    [Column("fk_referrer_doctor_id")]
    public int FkReferrerDoctorId { get; set; }

    [MaxLength(200)]
    [Column("colleague_name")]
    public string ColleagueName { get; set; } = null!;

    [MaxLength(20)]
    [Column("colleague_mobile")]
    public string ColleagueMobile { get; set; } = null!;

    [MaxLength(200)]
    [Column("colleague_specialty")]
    public string? ColleagueSpecialty { get; set; }

    [Column("note")]
    public string? Note { get; set; }

    [MaxLength(50)]
    [Column("status")]
    public string Status { get; set; } = "pending";

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("FkReferrerDoctorId")]
    public Doctor? Doctor { get; set; }
}
