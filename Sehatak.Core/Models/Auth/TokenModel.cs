using Sehatak.Core.Enums;

namespace Sehatak.Core.Models.Auth;

public class TokenModel
{
    public string Token { get; set; } = string.Empty;
    public string? RefreshToken { get; set; }
    public DateTime Expiration { get; set; }
    public int DoctorId { get; set; }
    public UserRole Role { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? SpecialtyName { get; set; }
    public string? SpecialtyNameAr { get; set; }
}
