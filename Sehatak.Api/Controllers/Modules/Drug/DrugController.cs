using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Drug;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Drug;

/// <summary>Suggestions for the prescription, for the doctor only. The list itself is under api/admin/drugs.</summary>
[ApiController]
[Route("api/drugs")]
[Authorize]
public class DrugController(IDrugService drugService) : ControllerBase
{
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? q) =>
        Ok(ApiResponse<IEnumerable<DrugModel>>.Success(await drugService.SearchAsync(q)));
}
