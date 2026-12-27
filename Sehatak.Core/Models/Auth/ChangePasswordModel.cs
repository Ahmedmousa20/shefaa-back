using System.ComponentModel.DataAnnotations;

namespace Sehatak.Core.Models.Auth;

public class ChangePasswordModel
{
    [Required, MaxLength(72)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(72)]
    public string NewPassword { get; set; } = string.Empty;
}
