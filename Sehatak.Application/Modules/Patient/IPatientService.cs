using Sehatak.Application.Generic;
using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Application.Modules.Patient;

public interface IPatientService : IGenericService<Core.Entities.Patient, PatientModel, PatientFilterParams>
{
    Task<ApiResponse<PatientModel>> CreateAsync(PatientModel model, int doctorId);

    /// <summary>The doctor's patients with this mobile, the oldest first. A family can share one number.</summary>
    Task<List<PatientModel>> GetByMobileAsync(string mobile, int doctorId);

    /// <summary>
    /// The patient a booking is for: a registered one, or a new one that is added now. Null for an online booking
    /// whose mobile is registered under another name: the clinic has to say who the patient is.
    /// </summary>
    Task<PatientModel?> GetOrCreateForBookingAsync(AppointmentModel booking, int doctorId, bool isOnline);
}
