using Sehatak.Application.Generic;
using Sehatak.Application.Modules.Files;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Appointment;

public interface IAppointmentService : IGenericService<Core.Entities.Appointment, AppointmentModel, AppointmentFilterParams>
{
    Task<Dictionary<string, List<AppointmentModel>>> GetTodayQueueAsync(int doctorId);
    Task<WaitingScreenModel> GetWaitingScreenDataAsync(int doctorId);
    Task<AppointmentModel> TransitionStatusAsync(int appointmentId, AppointmentStatus newStatus);
    Task SetUrgentAsync(int appointmentId, bool isUrgent);
    Task CollectFeeAsync(int appointmentId, CollectFeeModel model);
    Task<StoredFile?> OpenPaymentAttachmentAsync(int appointmentId);

    /// <summary>Free start times ("05:20 PM") of a branch. Online patients are also held to the booking window.</summary>
    Task<List<string>> GetAvailableSlotsAsync(int branchId, DateOnly date, VisitType visitType, int doctorId, bool isOnline);

    /// <summary>Books from the public page (isOnline) or from the clinic's dashboard.</summary>
    Task<AppointmentModel> CreateBookingAsync(AppointmentModel model, int doctorId, bool isOnline);

    /// <summary>Says who the patient of an online booking is, when its mobile is registered under another name.</summary>
    Task ChoosePatientAsync(int appointmentId, ChoosePatientModel model);

    /// <summary>Corrects who a booking is for, until the examination starts. The booking keeps its place in the queue.</summary>
    Task ChangePatientAsync(int appointmentId, ChangePatientModel model);

    /// <summary>
    /// Books, moves or (null) cancels the follow-up of an examined appointment.
    /// Returns the follow-up as it is now, or null when there is none.
    /// </summary>
    Task<AppointmentModel?> SaveFollowUpAsync(Core.Entities.Appointment examined, AppointmentModel? model);
}

public class WaitingScreenModel
{
    public string? DoctorName { get; set; }
    public string? CurrentPatientName { get; set; }
    public int? CurrentQueueNumber { get; set; }
    public string? NextPatientName { get; set; }
    public int? NextQueueNumber { get; set; }
    public int WaitingCount { get; set; }
}
