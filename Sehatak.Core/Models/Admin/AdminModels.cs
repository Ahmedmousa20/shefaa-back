using System.ComponentModel.DataAnnotations;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Models.Admin;

public class AdminDoctorModel
{
    public int Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int FkSpecialtyId { get; set; }
    public string? SpecialtyName { get; set; }
    public string? SpecialtyNameAr { get; set; }
    public int BranchesCount { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreationDate { get; set; }
}

public class SetActiveModel
{
    [Required]
    public bool? IsActive { get; set; }
}

public class AdminSubscriptionModel
{
    public int Id { get; set; }
    public int FkDoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string DoctorEmail { get; set; } = string.Empty;
    public int Plan { get; set; }
    public SubscriptionStatus Status { get; set; }
    public bool HasReceipt { get; set; }
    public int? RequestedPlan { get; set; }
    public string? PaymentMethod { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

/// <summary>A plan as the admin sees and saves it.</summary>
public class AdminPlanModel : SubscriptionPlanModel
{
    /// <summary>Only for the trial.</summary>
    public int? TrialDays { get; set; }

    /// <summary>False hides the plan from doctors. The doctors who are on it keep it.</summary>
    public bool IsActive { get; set; } = true;

    // Computed
    public int DoctorsCount { get; set; }
}

public class ActivateSubscriptionModel
{
    [Required]
    public int? Plan { get; set; }
}

public class TrialDaysModel
{
    [Required, Range(1, 365)]
    public int? Days { get; set; }
}
