using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Demo;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models.Admin;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/demo-requests")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class AdminDemoRequestController : ControllerBase
{
    private readonly IDemoRequestService _service;

    public AdminDemoRequestController(IDemoRequestService service)
    {
        _service = service;
    }

    [HttpPost("GetWithPaging")]
    public async Task<IActionResult> GetWithPaging(
        [FromBody] PagingAndSortingParams pagingParams, [FromQuery] AdminDemoRequestFilterParams filter) =>
        Ok(ApiResponse<PaginatedResult<AdminDemoRequestModel>>.Success(await _service.GetAsync(pagingParams, filter)));

    [HttpPut("{id}/contacted")]
    public async Task<IActionResult> SetContacted(int id, [FromQuery] bool value)
    {
        await _service.SetContactedAsync(id, value);
        return Ok(ApiResponse<bool>.Success(true));
    }
}
