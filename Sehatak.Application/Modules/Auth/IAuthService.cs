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
    Task LogoutAsync(string refreshToken);
    Task<bool> IsSlugAvailableAsync(string slug);
}
