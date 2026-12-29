using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.PageConfig;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.PageConfig;

/// <summary>The published sections, to read. The page editor changes them.</summary>
[ApiController]
[Authorize]
[Route("api/page-sections")]
public class PageSectionController : ControllerBase
{
    private readonly IPageSectionService _service;

    public PageSectionController(IPageSectionService service)
    {
        _service = service;
    }

    [HttpGet("by-doctor")]
    public async Task<IActionResult> GetByDoctor() =>
        Ok(ApiResponse<IEnumerable<PageSectionModel>>.Success(
            await _service.GetByDoctorAsync((int)HttpContext.Items["DoctorId"]!)));
}
