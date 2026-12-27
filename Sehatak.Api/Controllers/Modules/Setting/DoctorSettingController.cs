using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.Setting;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Setting;

[ApiController]
[Route("api/doctor-settings")]
[Authorize]
public class DoctorSettingController : ControllerBase
{
    private readonly IDoctorSettingService _service;

    public DoctorSettingController(IDoctorSettingService service)
    {
        _service = service;
    }

    private int DoctorId => HttpContext.Items["DoctorId"] as int?
        ?? throw new UnauthorizedAccessException("Doctor ID not found in token.");

    [HttpGet("booking")]
    public async Task<IActionResult> GetBooking() =>
        Ok(ApiResponse<BookingSettingsModel>.Success(await _service.GetBookingSettingsAsync(DoctorId)));

    [HttpPut("booking")]
    public async Task<IActionResult> UpdateBooking([FromBody] BookingSettingsModel model) =>
        Ok(ApiResponse<BookingSettingsModel>.Success(await _service.UpdateBookingSettingsAsync(DoctorId, model)));

    /// <summary>The booking dialog needs these, so assistants can read them.</summary>
    [HttpGet("payment-methods")]
    [AssistantAllowed]
    public async Task<IActionResult> GetPaymentMethods()
    {
        var settings = await _service.GetBookingSettingsAsync(DoctorId);
        return Ok(ApiResponse<PaymentMethodsModel>.Success(new PaymentMethodsModel
        {
            AcceptCash = settings.AcceptCash,
            AcceptElectronic = settings.AcceptElectronic
        }));
    }

    [HttpGet("domain")]
    public async Task<IActionResult> GetDomain() =>
        Ok(ApiResponse<DomainSettingsModel>.Success(await _service.GetDomainSettingsAsync(DoctorId)));

    [HttpPut("domain")]
    public async Task<IActionResult> UpdateDomain([FromBody] DomainSettingsModel model) =>
        Ok(ApiResponse<DomainSettingsModel>.Success(await _service.UpdateDomainSettingsAsync(DoctorId, model)));

    [HttpGet("prescription")]
    public async Task<IActionResult> GetPrescription() =>
        Ok(ApiResponse<PrescriptionSettingsModel>.Success(await _service.GetPrescriptionSettingsAsync(DoctorId)));

    [HttpPut("prescription")]
    public async Task<IActionResult> UpdatePrescription([FromBody] PrescriptionSettingsModel model) =>
        Ok(ApiResponse<PrescriptionSettingsModel>.Success(await _service.UpdatePrescriptionSettingsAsync(DoctorId, model)));
}
