using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("assistants")]
public class Assistant : TransactionEntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [MaxLength(200)]
    [Column("name")]
    public string Name { get; set; } = null!;

    [MaxLength(200)]
    [Column("email")]
    public string Email { get; set; } = null!;

    [MaxLength(500)]
    [Column("password_hash")]
    public string PasswordHash { get; set; } = null!;

    /// <summary>Access tokens issued before this moment no longer work.</summary>
    [Column("password_changed_at")]
    public DateTime? PasswordChangedAt { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
