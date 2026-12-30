using System.Text.RegularExpressions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.Common;
using Sehatak.Core.Entities;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;
using Sehatak.Infrastructure.UnitOfWork;

namespace Sehatak.Application.Modules.Doctor;

public partial class DoctorService : GenericService<Core.Entities.Doctor, DoctorModel, IDoctorRepository, DoctorFilterParams>, IDoctorService
{
    private const int MaxBioLength = 2000;
    private const int MaxListItems = 30;
    private const int MaxListItemLength = 200;

    private readonly IGenericRepository<Specialty> _specialtyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DoctorService(
        IDoctorRepository repository,
        IGenericRepository<Specialty> specialtyRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
        : base(repository, mapper)
    {
        _specialtyRepository = specialtyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<DoctorModel?> GetBySlugAsync(string slug)
    {
        var doctor = await _repository.FindByCondition(d => d.Slug == slug && d.IsActive)
            .Include(d => d.Specialty)
            .FirstOrDefaultAsync();

        return doctor == null ? null : _mapper.Map<DoctorModel>(doctor);
    }

    public async Task<DoctorModel?> GetByEmailAsync(string email)
    {
        var doctor = await _repository.FindByCondition(d => d.Email == email)
            .FirstOrDefaultAsync();

        return doctor == null ? null : _mapper.Map<DoctorModel>(doctor);
    }

    public async Task<bool> IsSlugAvailableAsync(string slug)
    {
        return !await _repository.FindByCondition(d => d.Slug == slug).IgnoreQueryFilters().AnyAsync();
    }

    public async Task UpdateProfilePhotoAsync(int doctorId, string photoUrl)
    {
        var doctor = await _repository.GetByIdAsync(doctorId)
            ?? throw new NotFoundException($"Doctor {doctorId} not found.");

        doctor.PhotoUrl = photoUrl;
        _repository.Update(doctor);
        await _repository.SaveChangesAsync();
    }

    /// <summary>The signed-in doctor with the specialty, qualifications and services.</summary>
    public async Task<DoctorModel> GetProfileAsync(int doctorId) =>
        _mapper.Map<DoctorModel>(await LoadProfileAsync(doctorId));

    /// <summary>
    /// Saves what the profile form shows. The link, photo, email and page template have their own endpoints.
    /// </summary>
    public override async Task<ApiResponse<DoctorModel>> UpdateAsync(DoctorModel dto)
    {
        Validate(dto);
        var qualifications = CleanList(dto.Qualifications);
        var services = CleanList(dto.Services);
        if (!await _specialtyRepository.AnyAsync(s => s.Id == dto.FkSpecialtyId))
            throw new BusinessValidationException("Choose a specialty.", "SETTINGS.INVALID_SPECIALTY");

        var doctor = await _repository.GetForUpdateAsync(dto.Id)
            ?? throw new NotFoundException($"Doctor {dto.Id} not found.");
        // Leaving a sensitive specialty would show the records of its patients to other doctors
        if (doctor.FkSpecialtyId != dto.FkSpecialtyId && doctor.Specialty!.IsSensitive)
            throw new BusinessValidationException("Contact Shefaa to change this specialty.", "SETTINGS.SENSITIVE_SPECIALTY");
        doctor.DisplayName = dto.DisplayName;
        doctor.FkSpecialtyId = dto.FkSpecialtyId;
        doctor.AcademicTitle = dto.AcademicTitle;
        doctor.Bio = dto.Bio;
        doctor.YearsOfExperience = dto.YearsOfExperience;
        doctor.Phone = dto.Phone;
        doctor.Whatsapp = dto.Whatsapp;
        doctor.FacebookUrl = dto.FacebookUrl;
        doctor.InstagramUrl = dto.InstagramUrl;

        // A request without a list leaves the stored one as it is
        if (qualifications != null)
        {
            doctor.Qualifications.Clear();
            foreach (var (title, index) in qualifications.Select((title, index) => (title, index)))
                doctor.Qualifications.Add(new DoctorQualification { FkDoctorId = doctor.Id, Title = title, SortOrder = index, CreationDate = DateTime.UtcNow });
        }
        if (services != null)
        {
            doctor.Services.Clear();
            foreach (var (name, index) in services.Select((name, index) => (name, index)))
                doctor.Services.Add(new DoctorServiceEntity { FkDoctorId = doctor.Id, Name = name, SortOrder = index, CreationDate = DateTime.UtcNow });
        }

        await _repository.SaveChangesAsync();
        return ApiResponse<DoctorModel>.Success(await GetProfileAsync(doctor.Id));
    }

    /// <summary>The old link stops working at once, and another doctor may take it.</summary>
    public async Task<string> UpdateSlugAsync(int doctorId, string slug)
    {
        if (!SlugRules.IsValid(slug))
            throw new BusinessValidationException(
                "A link has 3 to 50 lowercase English letters, digits or hyphens.", "AUTH.INVALID_SLUG");

        // The lock keeps two doctors from taking the same link together
        return await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var isTaken = await _repository.FindByCondition(d => d.Slug == slug && d.Id != doctorId)
                .IgnoreQueryFilters().AnyAsync();
            if (isTaken) throw new SlugAlreadyTakenException(slug);

            var doctor = await _repository.GetByIdAsync(doctorId)
                ?? throw new NotFoundException($"Doctor {doctorId} not found.");
            doctor.Slug = slug;
            await _repository.SaveChangesAsync();
            return slug;
        }, $"slug:{slug}");
    }

    public async Task<IEnumerable<string>> GetQualificationsAsync(int doctorId) =>
        (await LoadProfileAsync(doctorId)).Qualifications.OrderBy(q => q.SortOrder).Select(q => q.Title);

    public async Task<IEnumerable<string>> GetServicesAsync(int doctorId) =>
        (await LoadProfileAsync(doctorId)).Services.OrderBy(s => s.SortOrder).Select(s => s.Name);

    private async Task<Core.Entities.Doctor> LoadProfileAsync(int doctorId) =>
        await _repository.GetProfileAsync(doctorId)
        ?? throw new NotFoundException($"Doctor {doctorId} not found.");

    // ── Rules ──

    private static void Validate(DoctorModel dto)
    {
        dto.DisplayName = dto.DisplayName?.Trim() ?? string.Empty;
        if (dto.DisplayName.Length is 0 or > 200)
            throw new BusinessValidationException("Enter the name patients see.", "SETTINGS.NAME_REQUIRED");

        dto.AcademicTitle = Optional(dto.AcademicTitle);
        dto.Bio = Optional(dto.Bio);
        if (dto.AcademicTitle?.Length > 200 || dto.Bio?.Length > MaxBioLength)
            throw new BusinessValidationException("The text is too long.", "SETTINGS.TEXT_TOO_LONG");

        if (dto.YearsOfExperience is < 0 or > 80)
            throw new BusinessValidationException("Years of experience go from 0 to 80.", "SETTINGS.INVALID_EXPERIENCE");

        if (!MobileNumber.TryNormalize(dto.Whatsapp, out var whatsapp))
            throw new BusinessValidationException("Enter a valid WhatsApp number.", "BOOKING.INVALID_MOBILE");
        dto.Whatsapp = whatsapp;

        dto.Phone = Optional(dto.Phone);
        if (dto.Phone != null)
        {
            // Mobiles, landlines (02…) and short hotlines (16xxx)
            dto.Phone = MobileNumber.ToLatinDigits(dto.Phone).Replace(" ", "").Replace("-", "");
            if (!ClinicPhone().IsMatch(dto.Phone))
                throw new BusinessValidationException("Enter a valid clinic phone.", "SETTINGS.INVALID_PHONE");
        }

        dto.FacebookUrl = SocialUrl(dto.FacebookUrl, "facebook.com", "fb.com");
        dto.InstagramUrl = SocialUrl(dto.InstagramUrl, "instagram.com");
    }

    private static string? Optional(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>Trims, drops empty and repeated entries, and checks the size of the list.</summary>
    private static List<string>? CleanList(IEnumerable<string>? items)
    {
        if (items == null) return null;
        var clean = items.Select(Optional).OfType<string>().Distinct().ToList();
        if (clean.Count > MaxListItems || clean.Any(item => item.Length > MaxListItemLength))
            throw new BusinessValidationException(
                $"A list has up to {MaxListItems} entries of {MaxListItemLength} characters.", "SETTINGS.LIST_TOO_LONG");
        return clean;
    }

    // These links are shown to patients, so only pages of that network are accepted
    private static string? SocialUrl(string? text, params string[] hosts)
    {
        var url = Optional(text);
        if (url == null) return null;
        if (!url.Contains("://")) url = "https://" + url;

        var isValid = url.Length <= 500
            && Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            && hosts.Any(host => uri.Host.Equals(host, StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith("." + host, StringComparison.OrdinalIgnoreCase));
        return isValid ? url : throw new BusinessValidationException("Enter the link of your page.", "SETTINGS.INVALID_SOCIAL_URL");
    }

    [GeneratedRegex("^(\\+?[0-9]{7,15}|[0-9]{5})$")]
    private static partial Regex ClinicPhone();
}
