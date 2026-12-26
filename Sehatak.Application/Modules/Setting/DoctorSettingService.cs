using System.Globalization;
using Sehatak.Core.Entities;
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

    private readonly IGenericRepository<DoctorSetting> _repository;

    public DoctorSettingService(IGenericRepository<DoctorSetting> repository)
    {
        _repository = repository;
    }

    public async Task<BookingSettingsModel> GetBookingSettingsAsync(int doctorId)
    {
        var rows = await _repository.ListAsync(s => s.FkDoctorId == doctorId);
        var values = rows.ToDictionary(s => s.SettingKey, s => s.SettingValue);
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
