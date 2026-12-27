using Sehatak.Core.Enums;

namespace Sehatak.Core.Models.Public;

/// <summary>
/// Everything the public doctor page needs in a single API response.
/// </summary>
public class PublicDoctorProfileModel
{
    // ── Doctor Info ──
    public string DisplayName { get; set; } = string.Empty;
    public string SpecialtyName { get; set; } = string.Empty;
    public string? SpecialtyNameAr { get; set; }
    public string? AcademicTitle { get; set; }
    public string? Bio { get; set; }
    public string? PhotoUrl { get; set; }
    public int YearsOfExperience { get; set; }
    public string? Whatsapp { get; set; }
    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public PageTemplate PageTemplate { get; set; }

    // ── Booking ──
    public bool AutoConfirmOnline { get; set; }
    public int BookingWindowDays { get; set; }
    public bool AcceptCash { get; set; }
    public bool AcceptElectronic { get; set; }
    /// <summary>The booking form asks for the patient's consent only when messages are really sent.</summary>
    public bool IsWhatsAppConnected { get; set; }

    // ── Stats ──
    public int BranchesCount { get; set; }

    // ── Collections ──
    public List<string> Qualifications { get; set; } = [];
    public List<string> Services { get; set; } = [];
    public List<PublicBranchModel> Branches { get; set; } = [];
    public List<PortfolioEntryModel> PortfolioItems { get; set; } = [];
    public List<PublicPageSectionModel> PageSections { get; set; } = [];

    // ── Page Texts (per language) ──
    public PublicPageTextModel? PageTextAr { get; set; }
    public PublicPageTextModel? PageTextEn { get; set; }
}

public class PublicBranchModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? CityName { get; set; }
    public string? CityNameAr { get; set; }
    public string? Address { get; set; }
    public decimal ConsultationFee { get; set; }
    public decimal FollowupFee { get; set; }
    public int ConsultationDuration { get; set; }
    public int FollowupDuration { get; set; }
    public int ActiveDaysCount { get; set; }
    public List<PublicWorkingDayModel> WorkingDays { get; set; } = [];
}

public class PublicWorkingDayModel
{
    public DayOfWeekAr DayOfWeek { get; set; }
    public bool IsActive { get; set; }
    public TimeSpan FromTime { get; set; }
    public TimeSpan ToTime { get; set; }
}

public class PublicPageSectionModel
{
    public string SectionKey { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsEnabled { get; set; }
}

public class PublicPageTextModel
{
    public string Language { get; set; } = "ar";
    public string? Bio { get; set; }
    public string? PatientMessage { get; set; }
    public string? PatientPromise { get; set; }
}
