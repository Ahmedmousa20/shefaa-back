using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Sehatak.Api.Controllers.GenericBase;
using Sehatak.Api.Filters;
using Sehatak.Application.Modules.Appointment;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Modules.Appointment;

[Route("api/appointments")]
[AssistantAllowed]
public class AppointmentController : GenericBaseController<Core.Entities.Appointment, AppointmentModel, IAppointmentService, AppointmentFilterParams>
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentController(IAppointmentService service) : base(service)
    {
        _appointmentService = service;
    }

    [HttpPost("confirm/{id}")]
    public async Task<IActionResult> Confirm(int id)
    {
        await _appointmentService.TransitionStatusAsync(id, AppointmentStatus.Confirmed);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost("choose-patient/{id}")]
    public async Task<IActionResult> ChoosePatient(int id, [FromBody] ChoosePatientModel model)
    {
        await _appointmentService.ChoosePatientAsync(id, model);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost("change-patient/{id}")]
    public async Task<IActionResult> ChangePatient(int id, [FromBody] ChangePatientModel model)
    {
        await _appointmentService.ChangePatientAsync(id, model);
        return Ok(ApiResponse<bool>.Success(true));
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
    public async Task<IActionResult> Prioritize(int id, [FromQuery] bool urgent = true)
    {
        await _appointmentService.SetUrgentAsync(id, urgent);
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpPost("collect-fee/{id}")]
    public async Task<IActionResult> CollectFee(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CollectFeeModel? model)
    {
        await _appointmentService.CollectFeeAsync(id, model ?? new CollectFeeModel());
        return Ok(ApiResponse<bool>.Success(true));
    }

    [HttpGet("{id:int}/payment-attachment")]
    public async Task<IActionResult> GetPaymentAttachment(int id)
    {
        var file = await _appointmentService.OpenPaymentAttachmentAsync(id);
        return file == null ? NotFound() : File(file.Content, file.ContentType);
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
    public async Task<IActionResult> GetAvailableSlots(
        [FromQuery] int branchId, [FromQuery] string date, [FromQuery] VisitType visitType = VisitType.Consultation)
    {
        if (!DateOnly.TryParse(date, out var parsedDate))
            return BadRequest(ApiResponse<string>.Fail("COMMON.INVALID_DATE", "Invalid date format. Use yyyy-MM-dd."));

        var slots = await _appointmentService.GetAvailableSlotsAsync(
            branchId, parsedDate, visitType, GetDoctorId(), isOnline: false);
        return Ok(ApiResponse<List<string>>.Success(slots));
    }

    [HttpPost]
    public override async Task<IActionResult> Post([FromBody] AppointmentModel dto)
    {
        var result = await _appointmentService.CreateBookingAsync(dto, GetDoctorId(), isOnline: false);
        return Ok(result);
    }

    [Authorize(Roles = nameof(UserRole.Doctor))]
    [HttpDelete("{id}")]
    public override Task<IActionResult> Delete(int id) => base.Delete(id);
}
