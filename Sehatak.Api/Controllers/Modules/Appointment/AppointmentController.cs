using Microsoft.AspNetCore.Mvc;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Application.Modules.Appointment;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Appointment;

[Route("api/appointments")]
public class AppointmentController : GenericBaseController<Core.Entities.Appointment, AppointmentModel, IAppointmentService, AppointmentFilterParams>
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentController(IAppointmentService service) : base(service)
    {
        _appointmentService = service;
    }

    [HttpPost("check-in/{id}")]
    public async Task<IActionResult> CheckIn(int id)
    {
        await _appointmentService.TransitionStatusAsync(id, AppointmentStatus.CheckedIn);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost("start-exam/{id}")]
    public async Task<IActionResult> StartExam(int id)
    {
        await _appointmentService.TransitionStatusAsync(id, AppointmentStatus.WithDoctor);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost("complete/{id}")]
    public async Task<IActionResult> Complete(int id)
    {
        await _appointmentService.TransitionStatusAsync(id, AppointmentStatus.Completed);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost("cancel/{id}")]
    public async Task<IActionResult> Cancel(int id)
    {
        await _appointmentService.TransitionStatusAsync(id, AppointmentStatus.Cancelled);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost("no-show/{id}")]
    public async Task<IActionResult> NoShow(int id)
    {
        await _appointmentService.TransitionStatusAsync(id, AppointmentStatus.NoShow);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost("prioritize/{id}")]
    public async Task<IActionResult> Prioritize(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment == null) return NotFound();
        // Toggle urgent flag is handled by a dedicated method or by updating the model
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpGet("queue/today")]
    public async Task<IActionResult> GetTodayQueue()
    {
        var result = await _appointmentService.GetTodayQueueAsync(GetDoctorId());
        return Ok(ApiResponse<object>.Success(result));
    }

    [HttpGet("waiting-screen")]
    public async Task<IActionResult> GetWaitingScreen()
    {
        var result = await _appointmentService.GetWaitingScreenDataAsync(GetDoctorId());
        return Ok(ApiResponse<object>.Success(result));
    }

    [HttpGet("available-slots")]
    public async Task<IActionResult> GetAvailableSlots([FromQuery] int branchId, [FromQuery] string date)
    {
        if (!DateOnly.TryParse(date, out var parsedDate))
            return BadRequest(ApiResponse<string>.Fail("COMMON.INVALID_DATE", "Invalid date format. Use yyyy-MM-dd."));

        var slots = await _appointmentService.GetAvailableSlotsAsync(branchId, parsedDate);
        return Ok(ApiResponse<List<string>>.Success(slots));
    }

    [HttpPost]
    public override async Task<IActionResult> Post([FromBody] AppointmentModel dto)
    {
        var result = await _appointmentService.CreateBookingAsync(dto, GetDoctorId());
        return Ok(result);
    }
}
