using System.Globalization;
using System.Text.RegularExpressions;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Setting;

/// <summary>
/// Reads and writes the key/value rows of doctor_settings as typed models. A missing row means the default.
/// </summary>
public partial class DoctorSettingService : IDoctorSettingService
{
    private const string AutoConfirmOnline = "auto_confirm_online";
    private const string BookingWindowDays = "booking_window_days";
    private const string NotifyMobile = "notify_mobile";
    private const string AcceptCash = "accept_cash";
    private const string AcceptElectronic = "accept_electronic";
    private const string CustomDomain = "custom_domain";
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
        if (bool.TryParse(values.GetValueOrDefault(AcceptCash), out var acceptCash))
            settings.AcceptCash = acceptCash;
        if (bool.TryParse(values.GetValueOrDefault(AcceptElectronic), out var acceptElectronic))
            settings.AcceptElectronic = acceptElectronic;
        settings.NotifyMobile = values.GetValueOrDefault(NotifyMobile) is { Length: > 0 } mobile ? mobile : null;

        return settings;
    }

    public async Task<BookingSettingsModel> UpdateBookingSettingsAsync(int doctorId, BookingSettingsModel model)
    {
        if (!model.AcceptCash && !model.AcceptElectronic)
            throw new BusinessValidationException("Keep at least one payment method on.", "SETTINGS.PAYMENT_METHOD_REQUIRED");

        if (string.IsNullOrWhiteSpace(model.NotifyMobile))
            model.NotifyMobile = null;
        else if (MobileNumber.TryNormalize(model.NotifyMobile, out var mobile))
            model.NotifyMobile = mobile;
        else
            throw new BusinessValidationException("Enter a valid mobile number.", "BOOKING.INVALID_MOBILE");

        await SaveAsync(doctorId, new Dictionary<string, string>
        {
            [AcceptCash] = model.AcceptCash.ToString(),
            [AcceptElectronic] = model.AcceptElectronic.ToString(),
            [NotifyMobile] = model.NotifyMobile ?? string.Empty,
            [AutoConfirmOnline] = model.AutoConfirmOnline.ToString(),
            [BookingWindowDays] = model.BookingWindowDays.ToString(CultureInfo.InvariantCulture)
        });
        return model;
    }

    public async Task<DomainSettingsModel> GetDomainSettingsAsync(int doctorId) => new()
    {
        CustomDomain = (await ReadAsync(doctorId)).GetValueOrDefault(CustomDomain) is { Length: > 0 } domain ? domain : null
    };

    public async Task<DomainSettingsModel> UpdateDomainSettingsAsync(int doctorId, DomainSettingsModel model)
    {
        var domain = model.CustomDomain?.Trim().ToLowerInvariant() ?? string.Empty;
        if (domain.Length > 0 && !DomainPattern().IsMatch(domain))
            throw new BusinessValidationException("Enter a domain such as www.example.com.", "SETTINGS.INVALID_DOMAIN");

        await SaveAsync(doctorId, new Dictionary<string, string> { [CustomDomain] = domain });
        return new DomainSettingsModel { CustomDomain = domain.Length > 0 ? domain : null };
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

    [GeneratedRegex("^([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\\.)+[a-z]{2,63}$")]
    private static partial Regex DomainPattern();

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
