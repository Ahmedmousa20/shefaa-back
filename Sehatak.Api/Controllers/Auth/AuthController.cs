using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.Auth;
using Sehatak.Core.Models.Auth;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Auth;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [HumanCheck]
    public async Task<IActionResult> Register([FromBody] RegisterModel model)
    {
        var result = await _authService.RegisterAsync(model);
        return Ok(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Login([FromBody] LoginModel model)
    {
        var result = await _authService.LoginAsync(model);
        return Ok(result);
    }

    [HttpPost("login-assistant")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> LoginAssistant([FromBody] LoginModel model)
    {
        var result = await _authService.LoginAssistantAsync(model);
        return Ok(result);
    }

    [HttpPost("login-admin")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public IActionResult LoginAdmin([FromBody] LoginModel model)
    {
        return Ok(_authService.LoginAdmin(model));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        var result = await _authService.RefreshTokenAsync(request.RefreshToken);
        return Ok(ApiResponse<TokenModel>.Success(result));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
    {
        await _authService.LogoutAsync(request.RefreshToken);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPut("password")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
    {
        var doctorId = HttpContext.Items["DoctorId"] as int?
            ?? throw new UnauthorizedAccessException("Doctor ID not found in token.");
        return Ok(ApiResponse<TokenModel>.Success(await _authService.ChangePasswordAsync(doctorId, model)));
    }

    [HttpGet("check-slug/{slug}")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicRead)]
    public async Task<IActionResult> CheckSlugAvailability(string slug)
    {
        var isAvailable = await _authService.IsSlugAvailableAsync(slug);
        return Ok(ApiResponse<bool>.Success(isAvailable));
    }
}

public class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = null!;
}
