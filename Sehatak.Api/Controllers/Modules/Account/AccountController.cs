using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.Account;
using Sehatak.Application.Modules.Files;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Account;

/// <summary>
/// Assistants see what each patient owes, and add charges and payments. The clinic's totals, and
/// changing or deleting what was recorded, are for the doctor only.
/// </summary>
[ApiController]
[Route("api/accounts")]
[Authorize]
public class AccountController : ControllerBase
{
    private readonly IAccountService _service;
    private readonly IPaymentAttachmentService _attachmentService;

    public AccountController(IAccountService service, IPaymentAttachmentService attachmentService)
    {
        _service = service;
        _attachmentService = attachmentService;
    }

    private int DoctorId => HttpContext.Items["DoctorId"] as int?
        ?? throw new UnauthorizedAccessException("Doctor ID not found in token.");

    [HttpGet("days/{day}")]
    public async Task<IActionResult> GetDay(DateOnly day) =>
        Ok(ApiResponse<AccountDayDetailsModel>.Success(await _service.GetDayAsync(DoctorId, day)));

    [HttpGet("months/{year:int}/{month:int}")]
    public async Task<IActionResult> GetMonth(int year, int month) =>
        Ok(ApiResponse<List<AccountDayModel>>.Success(await _service.GetMonthAsync(DoctorId, year, month)));

    [HttpGet("debt")]
    public async Task<IActionResult> GetDebt() =>
        Ok(ApiResponse<AccountDebtModel>.Success(await _service.GetDebtAsync(DoctorId)));

    [HttpGet("patients")]
    [AssistantAllowed]
    public async Task<IActionResult> GetBalances([FromQuery] PagingAndSortingParams paging, [FromQuery] AccountFilterParams filter) =>
        Ok(ApiResponse<PaginatedResult<PatientBalanceModel>>.Success(await _service.GetBalancesAsync(DoctorId, paging, filter)));

    [HttpGet("patients/{patientId:int}")]
    [AssistantAllowed]
    public async Task<IActionResult> GetPatientAccount(int patientId) =>
        Ok(ApiResponse<PatientAccountModel>.Success(await _service.GetPatientAccountAsync(DoctorId, patientId)));

    [HttpGet("charge-titles")]
    [AssistantAllowed]
    public async Task<IActionResult> GetTitles() =>
        Ok(ApiResponse<List<string>>.Success(await _service.GetTitlesAsync(DoctorId)));

    [HttpPost("charges")]
    [AssistantAllowed]
    public async Task<IActionResult> AddCharge([FromBody] SaveChargeModel model)
    {
        await _service.AddChargeAsync(DoctorId, model);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPut("charges/{id:int}")]
    public async Task<IActionResult> UpdateCharge(int id, [FromBody] SaveChargeModel model)
    {
        await _service.UpdateChargeAsync(DoctorId, id, model);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpDelete("charges/{id:int}")]
    public async Task<IActionResult> DeleteCharge(int id)
    {
        await _service.DeleteChargeAsync(DoctorId, id);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost("charges/{id:int}/payments")]
    [AssistantAllowed]
    public async Task<IActionResult> AddPayment(int id, [FromBody] SavePaymentModel model)
    {
        await _service.AddPaymentAsync(DoctorId, id, model);
        return Ok(ApiResponse<bool>.Success(true));
    }

    /// <summary>Uploads the picture or PDF of a transfer. The name it returns is sent with the payment.</summary>
    [HttpPost("attachments")]
    [AssistantAllowed]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    public async Task<IActionResult> UploadAttachment(IFormFile file)
    {
        await using var content = file.OpenReadStream();
        return Ok(ApiResponse<string>.Success(await _attachmentService.SaveAsync(DoctorId, content)));
    }

    [HttpGet("payments/{id:int}/attachment")]
    [AssistantAllowed]
    public async Task<IActionResult> GetAttachment(int id)
    {
        var file = await _service.OpenAttachmentAsync(DoctorId, id);
        return file == null ? NotFound() : File(file.Content, file.ContentType);
    }

    [HttpDelete("payments/{id:int}")]
    public async Task<IActionResult> DeletePayment(int id)
    {
        await _service.DeletePaymentAsync(DoctorId, id);
        return Ok(ApiResponse<bool>.Success(true));
    }
}
