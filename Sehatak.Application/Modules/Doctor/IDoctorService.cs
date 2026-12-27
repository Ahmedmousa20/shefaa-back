using Sehatak.Application.Generic;
using Sehatak.Core.Entities;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Doctor;

public interface IDoctorService : IGenericService<Core.Entities.Doctor, DoctorModel, DoctorFilterParams>
{
    Task<DoctorModel?> GetBySlugAsync(string slug);
    Task<DoctorModel?> GetByEmailAsync(string email);
    Task<bool> IsSlugAvailableAsync(string slug);
    Task<DoctorModel> GetProfileAsync(int doctorId);
    Task<string> UpdateSlugAsync(int doctorId, string slug);
    Task UpdateProfilePhotoAsync(int doctorId, string photoUrl);
    Task<IEnumerable<string>> GetQualificationsAsync(int doctorId);
    Task<IEnumerable<string>> GetServicesAsync(int doctorId);
}
