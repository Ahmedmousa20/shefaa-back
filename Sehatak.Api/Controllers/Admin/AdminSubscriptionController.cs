using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Admin;
using Sehatak.Application.Modules.Files;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models.Admin;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/subscriptions")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class AdminSubscriptionController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IFileStorageService _fileStorage;

    public AdminSubscriptionController(IAdminService adminService, IFileStorageService fileStorage)
    {
        _adminService = adminService;
        _fileStorage = fileStorage;
    }

    [HttpPost("GetWithPaging")]
    public async Task<IActionResult> GetWithPaging(
        [FromBody] PagingAndSortingParams pagingParams, [FromQuery] AdminSubscriptionFilterParams filter)
    {
        var result = await _adminService.GetSubscriptionsAsync(pagingParams, filter);
        return Ok(ApiResponse<PaginatedResult<AdminSubscriptionModel>>.Success(result));
    }

    [HttpPost("{id}/activate")]
    public async Task<IActionResult> Activate(int id, [FromBody] ActivateSubscriptionModel model)
    {
        await _adminService.ActivateSubscriptionAsync(id, model);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPut("{id}/trial-days")]
    public async Task<IActionResult> SetTrialDays(int id, [FromBody] TrialDaysModel model)
    {
        await _adminService.SetTrialDaysAsync(id, model.Days!.Value);
        return Ok(ApiResponse<bool>.Success(true));
    }

    /// <summary>For the doctors who sign up from now on.</summary>
    [HttpPut("trial-days")]
    public async Task<IActionResult> SetDefaultTrialDays([FromBody] TrialDaysModel model)
    {
        await _adminService.SetDefaultTrialDaysAsync(model.Days!.Value);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost("{id}/reject")]
    public async Task<IActionResult> Reject(int id)
    {
        await _adminService.RejectReceiptAsync(id);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpGet("{id}/receipt")]
    public async Task<IActionResult> GetReceipt(int id)
    {
        var path = await _adminService.GetReceiptUrlAsync(id);
        if (string.IsNullOrEmpty(path)) return NotFound();

        var receipt = await _fileStorage.OpenPrivateAsync(path);
        return receipt == null ? NotFound() : File(receipt.Content, receipt.ContentType);
    }
}
