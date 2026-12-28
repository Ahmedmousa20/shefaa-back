using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.WhatsApp;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.WhatsApp;

[Route("api/whatsapp-messages")]
public class WhatsAppMessageController : GenericBaseController<Core.Entities.WhatsAppMessage, WhatsAppMessageModel, IWhatsAppService, WhatsAppMessageFilterParams>
{
    private readonly IWhatsAppService _whatsAppService;
    private readonly IWhatsAppAccountService _accountService;

    public WhatsAppMessageController(IWhatsAppService service, IWhatsAppAccountService accountService) : base(service)
    {
        _whatsAppService = service;
        _accountService = accountService;
    }

    [HttpGet("usage")]
    public async Task<IActionResult> GetUsage()
    {
        var (sent, limit) = await _whatsAppService.GetMonthlyUsageAsync(GetDoctorId());
        return Ok(ApiResponse<object>.Success(new { sent, limit, isConnected = await _accountService.IsConnectedAsync(GetDoctorId()) }));
    }

    [HttpGet]
    public override async Task<IActionResult> GetAll() =>
        Ok(ApiResponse<IEnumerable<WhatsAppMessageModel>>.Success(await _whatsAppService.GetByDoctorIdAsync(GetDoctorId())));

    [HttpPost("GetWithPaging")]
    public override async Task<IActionResult> GetWithPaging(
        [FromBody] PagingAndSortingParams pagingParams, [FromQuery] WhatsAppMessageFilterParams? filter = null) =>
        Ok(ApiResponse<PaginatedResult<WhatsAppMessageModel>>.Success(await _whatsAppService.SearchAsync(GetDoctorId(), pagingParams, filter)));

    [HttpGet("counts")]
    public async Task<IActionResult> GetCounts() =>
        Ok(ApiResponse<List<WhatsAppMessageCountModel>>.Success(await _whatsAppService.GetCountsAsync(GetDoctorId())));

    /// <summary>Empties the clinic's log.</summary>
    [HttpDelete]
    public async Task<IActionResult> Clear()
    {
        await _whatsAppService.ClearAsync(GetDoctorId());
        return Ok(ApiResponse<bool>.Success(true));
    }

    // The rows are the log of what was really sent, so nobody writes them by hand.
    [HttpPost]
    public override Task<IActionResult> Post([FromBody] WhatsAppMessageModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpPut]
    public override Task<IActionResult> Put([FromBody] WhatsAppMessageModel dto) => Task.FromResult<IActionResult>(Forbid());

    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) => Task.FromResult<IActionResult>(Forbid());
}
