using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.PageConfig;
using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.PageConfig;

[Route("api/page-texts")]
public class PageTextController : GenericBaseController<PageText, PageTextModel, IPageTextService, BaseFilterParams>
{
    private readonly IPageTextService _pageTextService;

    public PageTextController(IPageTextService service) : base(service)
    {
        _pageTextService = service;
    }

    [HttpGet("by-language")]
    public async Task<IActionResult> GetByLanguage([FromQuery] string lang = "ar")
    {
        var doctorId = GetDoctorId();
        var result = await _pageTextService.GetByDoctorAndLanguageAsync(doctorId, lang);
        return Ok(ApiResponse<PageTextModel>.Success(result));
    }
}
