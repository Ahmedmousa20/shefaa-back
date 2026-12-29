using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities.Lookup;

[Table("governorates", Schema = "lookup")]
public class Governorate : EntityBase
{
    [MaxLength(200)]
    [Column("name")]
    public string Name { get; set; } = null!;

    [MaxLength(200)]
    [Column("name_ar")]
    public string NameAr { get; set; } = null!;

    // Navigation
    public ICollection<City> Cities { get; set; } = new List<City>();
}
