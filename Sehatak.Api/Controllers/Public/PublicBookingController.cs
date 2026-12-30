using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.PageConfig;
using Sehatak.Core.Models.Public;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Public;

[ApiController]
[Route("api/public/bookings")]
[AllowAnonymous]
public class PublicBookingController : ControllerBase
{
    private readonly IPublicPageService _service;

    public PublicBookingController(IPublicPageService service)
    {
        _service = service;
    }

    /// <summary>
    /// Patient creates a booking from the public page.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.PublicBooking)]
    [HumanCheck]
    public async Task<IActionResult> CreateBooking([FromBody] PublicBookingModel model) =>
        Ok(ApiResponse<PublicBookingResultModel>.Success(await _service.BookAsync(model)));
}
