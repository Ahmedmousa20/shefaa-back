using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.PageConfig;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.PageConfig;

/// <summary>The published texts, to read. The page editor changes them.</summary>
[ApiController]
[Authorize]
[Route("api/page-texts")]
public class PageTextController : ControllerBase
{
    private readonly IPageTextService _service;

    public PageTextController(IPageTextService service)
    {
        _service = service;
    }

    [HttpGet("by-language")]
    public async Task<IActionResult> GetByLanguage([FromQuery] string lang = "ar") =>
        Ok(ApiResponse<PageTextModel>.Success(
            await _service.GetByDoctorAndLanguageAsync((int)HttpContext.Items["DoctorId"]!, lang)));
}
