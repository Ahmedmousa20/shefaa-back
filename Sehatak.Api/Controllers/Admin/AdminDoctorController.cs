using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Admin;
using Sehatak.Application.Modules.Auth;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models.Admin;
using Sehatak.Core.Models.Auth;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/doctors")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class AdminDoctorController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IAuthService _authService;

    public AdminDoctorController(IAdminService adminService, IAuthService authService)
    {
        _adminService = adminService;
        _authService = authService;
    }

    [HttpPost("GetWithPaging")]
    public async Task<IActionResult> GetWithPaging(
        [FromBody] PagingAndSortingParams pagingParams, [FromQuery] AdminDoctorFilterParams filter)
    {
        var result = await _adminService.GetDoctorsAsync(pagingParams, filter);
        return Ok(ApiResponse<PaginatedResult<AdminDoctorModel>>.Success(result));
    }

    /// <summary>
    /// Creates the same account as the public registration, without signing in as the doctor.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] RegisterModel model)
    {
        var result = await _authService.RegisterAsync(model);
        return Ok(result.Error != null
            ? new ApiResponse<bool> { Error = result.Error }
            : ApiResponse<bool>.Success(true));
    }

    [HttpPut("{id}/active")]
    public async Task<IActionResult> SetActive(int id, [FromBody] SetActiveModel model)
    {
        await _adminService.SetDoctorActiveAsync(id, model.IsActive!.Value);
        return Ok(ApiResponse<bool>.Success(true));
    }
}
