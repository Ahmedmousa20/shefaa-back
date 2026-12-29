using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Assistant;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Assistant;

[Route("api/assistants")]
public class AssistantController : GenericBaseController<Core.Entities.Assistant, AssistantModel, IAssistantService, BaseFilterParams>
{
    private readonly IAssistantService _assistantService;

    public AssistantController(IAssistantService service) : base(service)
    {
        _assistantService = service;
    }

    [HttpPost]
    public override async Task<IActionResult> Post([FromBody] AssistantModel dto)
    {
        var result = await _assistantService.CreateAssistantAsync(dto, GetDoctorId());
        return Ok(result);
    }
}
