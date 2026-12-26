using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sehatak.Api.Filters;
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
    [EnableRateLimiting(RateLimitPolicies.PublicBooking)]
    public async Task<IActionResult> CreateBooking([FromBody] PublicBookingModel model)
    {
        var branch = await _unit.BranchService.GetByIdAsync(model.BranchId);
        var doctor = await _unit.DoctorService.GetByIdAsync(branch!.FkDoctorId);
        if (!doctor!.IsActive)
            return NotFound(ApiResponse<object>.Fail("DOCTOR_NOT_FOUND", "Doctor not found."));

        var booking = await _unit.AppointmentService.CreateBookingAsync(new AppointmentModel
        {
            FkBranchId = model.BranchId,
            PatientName = model.PatientName,
            PatientMobile = model.PatientMobile,
            AppointmentDate = model.AppointmentDate,
            TimeSlot = model.TimeSlot,
            VisitType = model.VisitType,
            BookingSource = BookingSource.Online,
            PaymentMethod = PaymentMethod.Cash
        }, branch.FkDoctorId, isOnline: true);

        return Ok(ApiResponse<PublicBookingResultModel>.Success(new PublicBookingResultModel
        {
            AppointmentDate = booking.AppointmentDate,
            TimeSlot = booking.TimeSlot,
            VisitType = booking.VisitType,
            Status = booking.Status,
            FeeAmount = booking.FeeAmount
        }));
    }
}
