using System.ComponentModel.DataAnnotations;

namespace Sehatak.Core.Models;

public class SpecialtyModel
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string NameAr { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    /// <summary>Required, so that a request that forgets it can't open the records of a sensitive specialty.</summary>
    [Required]
    public bool? IsSensitive { get; set; }
}
