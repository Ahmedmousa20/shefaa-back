using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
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
    public async Task<IActionResult> Register([FromBody] RegisterModel model)
    {
        var result = await _authService.RegisterAsync(model);
        return Ok(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginModel model)
    {
        var result = await _authService.LoginAsync(model);
        return Ok(result);
    }

    [HttpPost("login-assistant")]
    [AllowAnonymous]
    public async Task<IActionResult> LoginAssistant([FromBody] LoginModel model)
    {
        var result = await _authService.LoginAssistantAsync(model);
        return Ok(result);
    }

    [HttpPost("login-admin")]
    [AllowAnonymous]
    [EnableRateLimiting("admin-login")]
    public IActionResult LoginAdmin([FromBody] LoginModel model)
    {
        return Ok(_authService.LoginAdmin(model));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        var result = await _authService.RefreshTokenAsync(request.Token, request.RefreshToken);
        return Ok(result);
    }

    [HttpGet("check-slug/{slug}")]
    [AllowAnonymous]
    public async Task<IActionResult> CheckSlugAvailability(string slug)
    {
        var isAvailable = await _authService.IsSlugAvailableAsync(slug);
        return Ok(ApiResponse<bool>.Success(isAvailable));
    }
}

public class RefreshTokenRequest
{
    public string Token { get; set; } = null!;
    public string RefreshToken { get; set; } = null!;
}
