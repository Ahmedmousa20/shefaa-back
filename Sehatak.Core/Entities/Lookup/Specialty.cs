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

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    [Column("last_update_date")]
    public DateTime? LastUpdateDate { get; set; }
}
