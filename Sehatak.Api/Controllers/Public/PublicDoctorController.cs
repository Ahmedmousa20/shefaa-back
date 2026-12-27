using System.Globalization;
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
[Route("api/public/doctors")]
[AllowAnonymous]
public class PublicDoctorController : ControllerBase
{
    private readonly IUnit _unit;

    public PublicDoctorController(IUnit unit)
    {
        _unit = unit;
    }

    /// <summary>
    /// Get full public doctor profile by slug (for the public portfolio page).
    /// </summary>
    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        var doctor = await _unit.DoctorService.GetBySlugAsync(slug);
        if (doctor == null)
            return NotFound(ApiResponse<object>.Fail("DOCTOR_NOT_FOUND", "Doctor not found."));

        // Build full public profile
        var branches = await _unit.BranchService.GetByDoctorIdAsync(doctor.Id);
        var pageSections = await _unit.PageSectionService.GetByDoctorAsync(doctor.Id);
        var pageTextAr = await _unit.PageTextService.GetByDoctorAndLanguageAsync(doctor.Id, "ar");
        var pageTextEn = await _unit.PageTextService.GetByDoctorAndLanguageAsync(doctor.Id, "en");
        var portfolio = await _unit.PortfolioItemService.GetByDoctorIdAsync(doctor.Id);
        var qualifications = await _unit.DoctorService.GetQualificationsAsync(doctor.Id);
        var services = await _unit.DoctorService.GetServicesAsync(doctor.Id);

        var branchList = branches.Where(b => b.IsActive).ToList();

        var profile = new PublicDoctorProfileModel
        {
            DisplayName = doctor.DisplayName,
            SpecialtyName = doctor.SpecialtyName ?? string.Empty,
            AcademicTitle = doctor.AcademicTitle,
            PhotoUrl = doctor.PhotoUrl,
            YearsOfExperience = doctor.YearsOfExperience,
            Whatsapp = doctor.Whatsapp,
            FacebookUrl = doctor.FacebookUrl,
            InstagramUrl = doctor.InstagramUrl,
            PageTemplate = doctor.PageTemplate,
            BranchesCount = branchList.Count,
            Branches = branchList.Select(b => new PublicBranchModel
            {
                Id = b.Id,
                Name = b.Name,
                CityName = b.CityName,
                Address = b.Address,
                ConsultationFee = b.ConsultationFee,
                FollowupFee = b.FollowupFee,
                ConsultationDuration = b.ConsultationDuration,
                FollowupDuration = b.FollowupDuration,
                ActiveDaysCount = b.WorkingDays?.Count(d => d.IsActive) ?? 0,
                WorkingDays = (b.WorkingDays ?? []).Select(wd => new PublicWorkingDayModel
                {
                    DayOfWeek = wd.DayOfWeek,
                    IsActive = wd.IsActive,
                    FromTime = wd.FromTime,
                    ToTime = wd.ToTime
                }).ToList()
            }).ToList(),
            PageSections = pageSections.Select(ps => new PublicPageSectionModel
            {
                SectionKey = ps.SectionKey,
                SortOrder = ps.SortOrder,
                IsEnabled = ps.IsEnabled
            }).ToList(),
            PageTextAr = ToPublicPageText(pageTextAr),
            PageTextEn = ToPublicPageText(pageTextEn),
            PortfolioItems = portfolio.Where(p => p.IsPublished).Select(p => new PublicPortfolioItemModel
            {
                ItemType = p.ItemType,
                Content = p.Content,
                SortOrder = p.SortOrder
            }).ToList(),
            Qualifications = qualifications.ToList(),
            Services = services.ToList()
        };

        return Ok(ApiResponse<PublicDoctorProfileModel>.Success(profile));
    }

    private static PublicPageTextModel? ToPublicPageText(PageTextModel? text) =>
        text == null
            ? null
            : new PublicPageTextModel
            {
                Language = text.Language,
                Bio = text.Bio,
                PatientMessage = text.PatientMessage,
                PatientPromise = text.PatientPromise
            };

    /// <summary>
    /// Get available time slots for a branch on a specific date.
    /// </summary>
    [HttpGet("{slug}/slots")]
    [EnableRateLimiting(RateLimitPolicies.PublicRead)]
    public async Task<IActionResult> GetAvailableSlots(string slug, [FromQuery] int branchId, [FromQuery] string date,
        [FromQuery] VisitType visitType = VisitType.Consultation)
    {
        var doctor = await _unit.DoctorService.GetBySlugAsync(slug);
        if (doctor == null)
            return NotFound(ApiResponse<object>.Fail("DOCTOR_NOT_FOUND", "Doctor not found."));

        if (!DateOnly.TryParse(date, CultureInfo.InvariantCulture, out var parsedDate))
            return BadRequest(ApiResponse<object>.Fail("COMMON.INVALID_DATE", "Invalid date format. Use yyyy-MM-dd."));

        var slots = await _unit.AppointmentService.GetAvailableSlotsAsync(
            branchId, parsedDate, visitType, doctor.Id, isOnline: true);

        return Ok(ApiResponse<List<string>>.Success(slots));
    }
}
