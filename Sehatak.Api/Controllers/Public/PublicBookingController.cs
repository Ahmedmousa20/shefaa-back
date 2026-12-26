using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sehatak.Application.Modules.Unit;
using Sehatak.Core.Enums;
using Sehatak.Core.Models;
using Sehatak.Core.Models.Public;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Controllers.Public;

[ApiController]
[Route("api/public/bookings")]
[AllowAnonymous]
public class PublicBookingController : ControllerBase
{
    private readonly IUnit _unit;

    public PublicBookingController(IUnit unit)
    {
        _unit = unit;
    }

    /// <summary>
    /// Patient creates a booking from the public page.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateBooking([FromBody] PublicBookingModel model)
    {
        // Resolve doctor from branch
        var branches = await _unit.BranchService.GetByIdAsync(model.BranchId);
        if (branches == null)
            return NotFound(ApiResponse<object>.Fail("BRANCH_NOT_FOUND", "Branch not found."));

        var appointmentModel = new AppointmentModel
        {
            FkBranchId = model.BranchId,
            PatientName = model.PatientName,
            PatientMobile = model.PatientMobile,
            AppointmentDate = model.AppointmentDate,
            TimeSlot = model.TimeSlot,
            VisitType = model.VisitType,
            BookingSource = BookingSource.Online,
            PaymentMethod = PaymentMethod.Cash,
            Status = AppointmentStatus.Pending
        };

        var result = await _unit.AppointmentService.CreateBookingAsync(appointmentModel, branches.FkDoctorId);
        return Ok(ApiResponse<AppointmentModel>.Success(result));
    }
}
