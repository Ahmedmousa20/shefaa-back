using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Admin;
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

    public AdminSubscriptionController(IAdminService adminService)
    {
        _adminService = adminService;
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

    [HttpPost("{id}/reject")]
    public async Task<IActionResult> Reject(int id)
    {
        await _adminService.RejectReceiptAsync(id);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpGet("{id}/receipt")]
    public async Task<IActionResult> GetReceipt(int id)
    {
        var receiptUrl = await _adminService.GetReceiptUrlAsync(id);
        if (string.IsNullOrEmpty(receiptUrl)) return NotFound();

        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", receiptUrl.TrimStart('/'));
        if (!System.IO.File.Exists(filePath)) return NotFound();

        var isPng = Path.GetExtension(filePath).Equals(".png", StringComparison.OrdinalIgnoreCase);
        return PhysicalFile(filePath, isPng ? "image/png" : "image/jpeg");
    }
}
