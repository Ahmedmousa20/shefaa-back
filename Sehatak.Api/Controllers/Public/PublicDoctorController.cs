using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.PageConfig;
using Sehatak.Core.Enums;
using Sehatak.Core.Models.Public;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Public;

[ApiController]
[Route("api/public/doctors")]
[AllowAnonymous]
public class PublicDoctorController : ControllerBase
{
    private readonly IPublicPageService _service;

    public PublicDoctorController(IPublicPageService service)
    {
        _service = service;
    }

    /// <summary>
    /// The published page behind a link.
    /// </summary>
    [HttpGet("{slug}")]
    [EnableRateLimiting(RateLimitPolicies.PublicRead)]
    public async Task<IActionResult> GetBySlug(string slug) =>
        Ok(ApiResponse<PublicDoctorProfileModel>.Success(await _service.GetAsync(slug)));

    /// <summary>
    /// Get available time slots for a branch on a specific date.
    /// </summary>
    [HttpGet("{slug}/slots")]
    [EnableRateLimiting(RateLimitPolicies.PublicRead)]
    public async Task<IActionResult> GetAvailableSlots(string slug, [FromQuery] int branchId, [FromQuery] string date,
        [FromQuery] VisitType visitType = VisitType.Consultation)
    {
        if (!DateOnly.TryParse(date, CultureInfo.InvariantCulture, out var parsedDate))
            return BadRequest(ApiResponse<object>.Fail("COMMON.INVALID_DATE", "Invalid date format. Use yyyy-MM-dd."));

        return Ok(ApiResponse<List<string>>.Success(await _service.GetSlotsAsync(slug, branchId, parsedDate, visitType)));
    }
}
