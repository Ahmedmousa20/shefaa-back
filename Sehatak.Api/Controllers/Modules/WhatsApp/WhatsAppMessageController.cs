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
        return Ok(ApiResponse<object>.Success(new { sent, limit, isConnected = _whatsAppService.IsConnected }));
    }

    [HttpGet]
    public override async Task<IActionResult> GetAll() =>
        Ok(ApiResponse<IEnumerable<WhatsAppMessageModel>>.Success(await _whatsAppService.GetByDoctorIdAsync(GetDoctorId())));

    // The rows are the log of what was really sent, so nobody writes them by hand.
    [HttpPost]
    public override Task<IActionResult> Post([FromBody] WhatsAppMessageModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpPut]
    public override Task<IActionResult> Put([FromBody] WhatsAppMessageModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(Forbid());
}
