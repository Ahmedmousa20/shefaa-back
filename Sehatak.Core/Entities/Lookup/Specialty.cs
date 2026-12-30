using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities.Lookup;

[Table("specialties", Schema = "lookup")]
public class Specialty : EntityBase
{
    [MaxLength(200)]
    [Column("name")]
    public string Name { get; set; } = null!;

    [MaxLength(200)]
    [Column("name_ar")]
    public string NameAr { get; set; } = null!;

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    /// <summary>What a patient has with the doctors of this specialty never shows to another doctor.</summary>
    [Column("is_sensitive")]
    public bool IsSensitive { get; set; }

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    [Column("last_update_date")]
    public DateTime? LastUpdateDate { get; set; }
}
