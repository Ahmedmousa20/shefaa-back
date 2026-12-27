using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Setting;

public interface IDoctorSettingService
{
    Task<BookingSettingsModel> GetBookingSettingsAsync(int doctorId);
    Task<BookingSettingsModel> UpdateBookingSettingsAsync(int doctorId, BookingSettingsModel model);
    Task<PrescriptionSettingsModel> GetPrescriptionSettingsAsync(int doctorId);
    Task<PrescriptionSettingsModel> UpdatePrescriptionSettingsAsync(int doctorId, PrescriptionSettingsModel model);
    Task<DomainSettingsModel> GetDomainSettingsAsync(int doctorId);
    Task<DomainSettingsModel> UpdateDomainSettingsAsync(int doctorId, DomainSettingsModel model);
}
