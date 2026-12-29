using System.ComponentModel.DataAnnotations;

namespace Sehatak.Core.Models.Auth;

public class LoginModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
