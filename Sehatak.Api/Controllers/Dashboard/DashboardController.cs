using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Dashboard;
using Sehatak.Core.Models.Dashboard;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Dashboard;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    private int GetDoctorId()
    {
        if (HttpContext.Items.TryGetValue("DoctorId", out var doctorIdObj) && doctorIdObj is int doctorId)
            return doctorId;
        throw new UnauthorizedAccessException("Doctor ID not found in token.");
    }

    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview()
    {
        var doctorId = GetDoctorId();
        var result = await _dashboardService.GetOverviewAsync(doctorId);
        return Ok(ApiResponse<DashboardOverviewModel>.Success(result));
    }

    [HttpGet("booking-trend")]
    public async Task<IActionResult> GetBookingTrend([FromQuery] int days = 14)
    {
        var doctorId = GetDoctorId();
        var result = await _dashboardService.GetBookingTrendAsync(doctorId, days);
        return Ok(ApiResponse<IEnumerable<BookingTrendModel>>.Success(result));
    }
}
