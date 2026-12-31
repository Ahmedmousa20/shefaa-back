using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.Files;
using Sehatak.Application.Modules.Subscription;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Subscription;

[Route("api/subscriptions")]
public class SubscriptionController : GenericBaseController<Core.Entities.Subscription, SubscriptionModel, ISubscriptionService, BaseFilterParams>
{
    private static readonly ImageRules ReceiptRules = new(5 * 1024 * 1024, AllowWebP: false, IsPrivate: true);

    private readonly ISubscriptionService _subscriptionService;
    private readonly IFileStorageService _fileStorage;

    public SubscriptionController(ISubscriptionService service, IFileStorageService fileStorage) : base(service)
    {
        _subscriptionService = service;
        _fileStorage = fileStorage;
    }

    [HttpGet("current")]
    public async Task<IActionResult> GetCurrentSubscription()
    {
        var result = await _subscriptionService.GetCurrentSubscriptionAsync(GetDoctorId());
        return Ok(ApiResponse<SubscriptionModel?>.Success(result));
    }

    [HttpGet("plans")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPlans()
    {
        var result = await _subscriptionService.GetPlansAsync();
        return Ok(ApiResponse<IEnumerable<SubscriptionPlanModel>>.Success(result));
    }

    /// <summary>How many days a new doctor tries the platform for free. The public pages show it.</summary>
    [HttpGet("trial-days")]
    [AllowAnonymous]
    public async Task<IActionResult> GetTrialDays() => Ok(ApiResponse<int>.Success(await _subscriptionService.GetTrialDaysAsync()));

    [HttpGet("payment-accounts")]
    public IActionResult GetPaymentAccounts() =>
        Ok(ApiResponse<IReadOnlyList<PaymentAccountModel>>.Success(_subscriptionService.GetPaymentAccounts()));

    [HttpPost("upload-receipt")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    public async Task<IActionResult> UploadReceipt(IFormFile file, [FromForm] PaymentRequestModel request)
    {
        // Before the file is stored
        await _subscriptionService.EnsureCanPayAsync(GetDoctorId(), request);

        await using var content = file.OpenReadStream();
        var path = await _fileStorage.SaveImageAsync(content, $"receipts/{GetDoctorId()}", ReceiptRules);
        await _subscriptionService.SubmitPaymentAsync(GetDoctorId(), request, path);
        return Ok(ApiResponse<bool>.Success(true));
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
        return Ok(ApiResponse<PlanLimitsUsageModel?>.Success(result));
    }
}
