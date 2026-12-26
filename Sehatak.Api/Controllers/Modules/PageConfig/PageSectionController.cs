using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.PageConfig;
using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.PageConfig;

[Route("api/page-sections")]
public class PageSectionController : GenericBaseController<PageSection, PageSectionModel, IPageSectionService, BaseFilterParams>
{
    private readonly IPageSectionService _pageSectionService;

    public PageSectionController(IPageSectionService service) : base(service)
    {
        _pageSectionService = service;
    }

    [HttpGet("by-doctor")]
    public async Task<IActionResult> GetByDoctor()
    {
        var doctorId = GetDoctorId();
        var result = await _pageSectionService.GetByDoctorAsync(doctorId);
        return Ok(ApiResponse<IEnumerable<PageSectionModel>>.Success(result));
    }

    [HttpPut("reorder")]
    public async Task<IActionResult> Reorder([FromBody] List<PageSectionModel> sections)
    {
        var doctorId = GetDoctorId();
        await _pageSectionService.ReorderAsync(doctorId, sections);
        return Ok(ApiResponse<bool>.Success(true));
    }
}
