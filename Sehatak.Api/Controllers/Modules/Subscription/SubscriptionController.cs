using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Subscription;

[Route("api/subscriptions")]
public class SubscriptionController : GenericBaseController<Core.Entities.Subscription, SubscriptionModel, ISubscriptionService, BaseFilterParams>
{
    private readonly ISubscriptionService _subscriptionService;

    public SubscriptionController(ISubscriptionService service) : base(service)
    {
        _subscriptionService = service;
    }

    [HttpGet("current")]
    public async Task<IActionResult> GetCurrentSubscription()
    {
        var result = await _subscriptionService.GetCurrentSubscriptionAsync(GetDoctorId());
        return Ok(ApiResponse<SubscriptionModel>.Success(result));
    }

    [HttpPost("upload-receipt")]
    public async Task<IActionResult> UploadReceipt(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(ApiResponse<string>.Fail("COMMON.FILE_REQUIRED", "Receipt image is required."));

        if (file.Length > 5 * 1024 * 1024)
            return BadRequest(ApiResponse<string>.Fail("COMMON.FILE_TOO_LARGE", "Receipt must be under 5 MB."));

        var allowedTypes = new[] { "image/jpeg", "image/png" };
        if (!allowedTypes.Contains(file.ContentType))
            return BadRequest(ApiResponse<string>.Fail("COMMON.INVALID_FILE_TYPE", "Only JPG and PNG are allowed."));

        var fileName = $"receipts/{GetDoctorId()}/{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        var filePath = Path.Combine(uploadsPath, fileName);

        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        var receiptUrl = $"/uploads/{fileName}";
        await _subscriptionService.UploadReceiptAsync(GetDoctorId(), receiptUrl);

        return Ok(ApiResponse<string>.Success(receiptUrl));
    }

    // Doctors must not change their own plan or status through the generic endpoints.
    [HttpPost]
    public override Task<IActionResult> Post([FromBody] SubscriptionModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpPut]
    public override Task<IActionResult> Put([FromBody] SubscriptionModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(Forbid());

    [HttpGet("plan-limits")]
    public async Task<IActionResult> GetPlanLimits()
    {
        var result = await _subscriptionService.GetPlanLimitsUsageAsync(GetDoctorId());
        return Ok(ApiResponse<object>.Success(result));
    }
}
