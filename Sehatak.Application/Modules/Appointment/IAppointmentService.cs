using Sehatak.Application.Generic;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Appointment;

public interface IAppointmentService : IGenericService<Core.Entities.Appointment, AppointmentModel, AppointmentFilterParams>
{
    Task<Dictionary<string, List<AppointmentModel>>> GetTodayQueueAsync(int doctorId);
    Task<WaitingScreenModel> GetWaitingScreenDataAsync(int doctorId);
    Task<AppointmentModel> TransitionStatusAsync(int appointmentId, AppointmentStatus newStatus);
    Task<List<string>> GetAvailableSlotsAsync(int branchId, DateOnly date);
    Task<AppointmentModel> CreateBookingAsync(AppointmentModel model, int doctorId);
}

public class WaitingScreenModel
{
    public string? DoctorName { get; set; }
    public string? CurrentPatientName { get; set; }
    public string? NextPatientName { get; set; }
    public int WaitingCount { get; set; }
}
