using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Lookup;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Lookup;

[ApiController]
[Route("api/cities")]
public class CityController : ControllerBase
{
    private readonly ICityService _service;

    public CityController(ICityService service)
    {
        _service = service;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll()
    {
        var result = await _service.GetActiveAsync();
        return Ok(ApiResponse<IEnumerable<CityModel>>.Success(result));
    }

    [HttpGet("/api/governorates")]
    [AllowAnonymous]
    public async Task<IActionResult> GetGovernorates()
    {
        var result = await _service.GetGovernoratesAsync();
        return Ok(ApiResponse<IEnumerable<GovernorateModel>>.Success(result));
    }
}
