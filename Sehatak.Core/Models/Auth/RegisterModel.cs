using System.ComponentModel.DataAnnotations;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Models.Auth;

/// <summary>
/// Combined registration model for the 3-step onboarding wizard.
/// </summary>
public class RegisterModel
{
    // ── Step 1: Account ──
    [Required, MaxLength(200)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    public int SpecialtyId { get; set; }

    [Required, MaxLength(20)]
    public string Mobile { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(72)]
    public string Password { get; set; } = string.Empty;

    public bool WhatsappOptIn { get; set; } = true;

    // ── Step 2: Clinic ──
    [MaxLength(200)]
    public string? ClinicName { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    public int? CityId { get; set; }

    [Range(0, 80)]
    public int YearsOfExperience { get; set; }

    [Range(0, 1000000)]
    public decimal ConsultationFee { get; set; }

    [Range(0, 1000000)]
    public decimal FollowupFee { get; set; }

    public List<RegisterWorkingDayModel>? WorkingDays { get; set; }

    // Photo is handled via separate file upload endpoint
    public string? PhotoUrl { get; set; }

    // ── Step 3: Publish ──
    [Required, MaxLength(100)]
    public string Slug { get; set; } = string.Empty;

    public PageTemplate PageTemplate { get; set; } = PageTemplate.Basic;
}

public class RegisterWorkingDayModel
{
    public DayOfWeekAr DayOfWeek { get; set; }
    public bool IsActive { get; set; }
    public string FromTime { get; set; } = "05:00 PM";
    public string ToTime { get; set; } = "10:00 PM";
}
