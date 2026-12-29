using Sehatak.Core.Models.Auth;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Application.Modules.Auth;

public interface IAuthService
{
    Task<ApiResponse<TokenModel>> RegisterAsync(RegisterModel model);
    Task<ApiResponse<TokenModel>> LoginAsync(LoginModel model);
    Task<ApiResponse<TokenModel>> LoginAssistantAsync(LoginModel model);
    ApiResponse<TokenModel> LoginAdmin(LoginModel model);
    Task<TokenModel> RefreshTokenAsync(string refreshToken);

    /// <summary>Ends every other sign-in of the doctor and returns a new one for this device.</summary>
    Task<TokenModel> ChangePasswordAsync(int doctorId, ChangePasswordModel model);
    Task LogoutAsync(string refreshToken);
    Task<bool> IsSlugAvailableAsync(string slug);
}
