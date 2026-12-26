using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities.Lookup;

[Table("cities", Schema = "lookup")]
public class City : EntityBase
{
    [MaxLength(200)]
    [Column("name")]
    public string Name { get; set; } = null!;

    [MaxLength(200)]
    [Column("name_ar")]
    public string NameAr { get; set; } = null!;

    [Column("fk_governorate_id")]
    public int? FkGovernorateId { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    [Column("last_update_date")]
    public DateTime? LastUpdateDate { get; set; }

    // Navigation
    [ForeignKey("FkGovernorateId")]
    public Governorate? Governorate { get; set; }
}
