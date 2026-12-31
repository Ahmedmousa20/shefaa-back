using System.ComponentModel.DataAnnotations;

namespace Sehatak.Core.Models.Auth;

public class LoginModel
{
    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Password { get; set; } = string.Empty;
}
