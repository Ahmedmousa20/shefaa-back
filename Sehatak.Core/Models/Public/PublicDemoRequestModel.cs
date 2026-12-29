using System.ComponentModel.DataAnnotations;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Models.Public;

/// <summary>The demo form of the company pages.</summary>
public class PublicDemoRequestModel
{
    [Required, EnumDataType(typeof(ClinicType))]
    public ClinicType? ClinicType { get; set; }

    [Required, MinLength(2), MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Mobile { get; set; } = string.Empty;

    [Required, EnumDataType(typeof(ContactTime))]
    public ContactTime? ContactTime { get; set; }

    [MaxLength(1000)]
    public string? Note { get; set; }
}
