using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class DoctorModel
{
    public int Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public int FkSpecialtyId { get; set; }
    public string? SpecialtyName { get; set; }
    public string? SpecialtyNameAr { get; set; }
    public string? AcademicTitle { get; set; }
    public string? Bio { get; set; }
    public string? PhotoUrl { get; set; }
    public int YearsOfExperience { get; set; }
    public string? Phone { get; set; }
    public string Whatsapp { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string Slug { get; set; } = string.Empty;
    public PageTemplate PageTemplate { get; set; }
    public bool WhatsappOptIn { get; set; }
    public bool IsActive { get; set; }
    public DateTime? TrialEndDate { get; set; }
    public DateTime CreationDate { get; set; }

    // Related collections
    public List<string>? Qualifications { get; set; }
    public List<string>? Services { get; set; }
}
