using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Automation;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Automation;

[ApiController]
[Route("api/automation-rules")]
[Authorize]
public class AutomationRuleController : ControllerBase
{
    private readonly IAutomationRuleService _service;

    public AutomationRuleController(IAutomationRuleService service)
    {
        _service = service;
    }

    private int DoctorId => HttpContext.Items["DoctorId"] as int?
        ?? throw new UnauthorizedAccessException("Doctor ID not found in token.");

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(ApiResponse<List<AutomationRuleModel>>.Success(await _service.GetAsync(DoctorId)));

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] AutomationRuleModel model) =>
        Ok(ApiResponse<AutomationRuleModel>.Success(await _service.AddAsync(DoctorId, model)));

    [HttpPut]
    public async Task<IActionResult> Put([FromBody] AutomationRuleModel model) =>
        Ok(ApiResponse<AutomationRuleModel>.Success(await _service.UpdateAsync(DoctorId, model)));

    [HttpPut("{id}/active")]
    public async Task<IActionResult> SetActive(int id, [FromBody] AutomationRuleStateModel model) =>
        Ok(ApiResponse<AutomationRuleModel>.Success(await _service.SetActiveAsync(DoctorId, id, model.IsActive)));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(DoctorId, id);
        return Ok(ApiResponse<bool>.Success(true));
    }
}
