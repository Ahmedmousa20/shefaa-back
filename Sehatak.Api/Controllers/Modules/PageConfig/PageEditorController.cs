using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.PageConfig;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.PageConfig;

[ApiController]
[Authorize]
[Route("api/page-editor")]
public class PageEditorController : ControllerBase
{
    private readonly IPageEditorService _service;

    public PageEditorController(IPageEditorService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Get() =>
        Ok(ApiResponse<PageEditorModel>.Success(await _service.GetAsync(DoctorId)));

    [HttpPut("draft")]
    public async Task<IActionResult> SaveDraft([FromBody] PageContentModel content) =>
        Ok(ApiResponse<PageEditorModel>.Success(await _service.SaveDraftAsync(DoctorId, content)));

    [HttpPost("publish")]
    public async Task<IActionResult> Publish([FromBody] PageContentModel content) =>
        Ok(ApiResponse<PageEditorModel>.Success(await _service.PublishAsync(DoctorId, content)));

    [HttpPost("photos")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    public async Task<IActionResult> AddPhoto(IFormFile file)
    {
        await using var content = file.OpenReadStream();
        return Ok(ApiResponse<string>.Success(await _service.SavePhotoAsync(DoctorId, content)));
    }

    private int DoctorId => (int)HttpContext.Items["DoctorId"]!;
}
