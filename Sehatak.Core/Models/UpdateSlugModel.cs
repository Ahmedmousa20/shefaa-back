using System.ComponentModel.DataAnnotations;

namespace Sehatak.Core.Models;

public class UpdateSlugModel
{
    [Required]
    public string Slug { get; set; } = string.Empty;
}
