using System.ComponentModel.DataAnnotations;

namespace Sehatak.Core.Models;

public class CityModel
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string NameAr { get; set; } = string.Empty;

    public int? FkGovernorateId { get; set; }
    public bool IsActive { get; set; }
}
