using System.Globalization;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Setting;

/// <summary>
/// Reads and writes the key/value rows of doctor_settings as typed models. A missing row means the default.
/// </summary>
public class DoctorSettingService : IDoctorSettingService
{
    private const string AutoConfirmOnline = "auto_confirm_online";
    private const string BookingWindowDays = "booking_window_days";
    private const string PrescriptionBrandingType = "prescription_branding";

    private readonly IGenericRepository<DoctorSetting> _repository;

    public DoctorSettingService(IGenericRepository<DoctorSetting> repository)
    {
        _repository = repository;
    }

    public async Task<BookingSettingsModel> GetBookingSettingsAsync(int doctorId)
    {
        var values = await ReadAsync(doctorId);
        var settings = new BookingSettingsModel();

        if (bool.TryParse(values.GetValueOrDefault(AutoConfirmOnline), out var autoConfirm))
            settings.AutoConfirmOnline = autoConfirm;
        if (int.TryParse(values.GetValueOrDefault(BookingWindowDays), out var days))
            settings.BookingWindowDays = days;

        return settings;
    }

    public async Task<BookingSettingsModel> UpdateBookingSettingsAsync(int doctorId, BookingSettingsModel model)
    {
        await SaveAsync(doctorId, new Dictionary<string, string>
        {
            [AutoConfirmOnline] = model.AutoConfirmOnline.ToString(),
            [BookingWindowDays] = model.BookingWindowDays.ToString(CultureInfo.InvariantCulture)
        });
        return model;
    }

    public async Task<PrescriptionSettingsModel> GetPrescriptionSettingsAsync(int doctorId)
    {
        var settings = new PrescriptionSettingsModel();
        if (Enum.TryParse<PrescriptionBranding>((await ReadAsync(doctorId)).GetValueOrDefault(PrescriptionBrandingType), out var branding))
            settings.BrandingType = branding;
        return settings;
    }

    public async Task<PrescriptionSettingsModel> UpdatePrescriptionSettingsAsync(int doctorId, PrescriptionSettingsModel model)
    {
        await SaveAsync(doctorId, new Dictionary<string, string> { [PrescriptionBrandingType] = ((int)model.BrandingType).ToString(CultureInfo.InvariantCulture) });
        return model;
    }

    private async Task<Dictionary<string, string?>> ReadAsync(int doctorId) =>
        (await _repository.ListAsync(s => s.FkDoctorId == doctorId)).ToDictionary(s => s.SettingKey, s => s.SettingValue);

    private async Task SaveAsync(int doctorId, Dictionary<string, string> values)
    {
        var existing = await _repository.ListAsync(s => s.FkDoctorId == doctorId && values.Keys.Contains(s.SettingKey));

        foreach (var (key, value) in values)
        {
            var row = existing.FirstOrDefault(s => s.SettingKey == key);
            if (row == null)
            {
                await _repository.AddAsync(new DoctorSetting { FkDoctorId = doctorId, SettingKey = key, SettingValue = value });
                continue;
            }

            row.SettingValue = value;
            _repository.Update(row);
        }

        await _repository.SaveChangesAsync();
    }
}
