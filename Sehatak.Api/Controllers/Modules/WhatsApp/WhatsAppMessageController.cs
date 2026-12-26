using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.WhatsApp;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.WhatsApp;

[Route("api/whatsapp-messages")]
public class WhatsAppMessageController : GenericBaseController<Core.Entities.WhatsAppMessage, WhatsAppMessageModel, IWhatsAppService, BaseFilterParams>
{
    private readonly IWhatsAppService _whatsAppService;

    public WhatsAppMessageController(IWhatsAppService service) : base(service)
    {
        _whatsAppService = service;
    }

    [HttpGet("usage")]
    public async Task<IActionResult> GetUsage()
    {
        var (sent, limit) = await _whatsAppService.GetMonthlyUsageAsync(GetDoctorId());
        return Ok(ApiResponse<object>.Success(new { sent, limit }));
    }
}
