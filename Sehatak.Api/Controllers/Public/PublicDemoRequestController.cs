using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.Demo;
using Sehatak.Core.Models.Public;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Public;

[ApiController]
[Route("api/public/demo-requests")]
[AllowAnonymous]
public class PublicDemoRequestController : ControllerBase
{
    private readonly IDemoRequestService _service;

    public PublicDemoRequestController(IDemoRequestService service)
    {
        _service = service;
    }

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.PublicBooking)]
    [HumanCheck]
    public async Task<IActionResult> Create([FromBody] PublicDemoRequestModel model)
    {
        await _service.CreateAsync(model);
        return Ok(ApiResponse<bool>.Success(true));
    }
}
