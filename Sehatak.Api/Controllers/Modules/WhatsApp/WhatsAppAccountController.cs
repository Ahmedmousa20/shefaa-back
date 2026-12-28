using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.WhatsApp;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.WhatsApp;

/// <summary>The clinic's own WhatsApp number. Only the doctor links or removes it.</summary>
[ApiController]
[Route("api/whatsapp-account")]
[Authorize]
public class WhatsAppAccountController : ControllerBase
{
    private readonly IWhatsAppAccountService _service;

    public WhatsAppAccountController(IWhatsAppAccountService service)
    {
        _service = service;
    }

    private int DoctorId => HttpContext.Items["DoctorId"] as int?
        ?? throw new UnauthorizedAccessException("Doctor ID not found in token.");

    [HttpGet]
    public async Task<IActionResult> Get() =>
        Ok(ApiResponse<WhatsAppAccountModel>.Success(await _service.GetAsync(DoctorId)));

    [HttpPost]
    public async Task<IActionResult> Connect([FromBody] ConnectWhatsAppModel model) =>
        Ok(ApiResponse<WhatsAppAccountModel>.Success(await _service.ConnectAsync(DoctorId, model)));

    [HttpDelete]
    public async Task<IActionResult> Disconnect()
    {
        await _service.DisconnectAsync(DoctorId);
        return Ok(ApiResponse<bool>.Success(true));
    }
}
