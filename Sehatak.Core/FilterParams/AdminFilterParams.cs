using Sehatak.Core.Enums;

namespace Sehatak.Core.FilterParams;

public class AdminDoctorFilterParams
{
    /// <summary>Matches the name, email or mobile.</summary>
    public string? Search { get; set; }
    public int? FkSpecialtyId { get; set; }
    public bool? IsActive { get; set; }
}

public class AdminSubscriptionFilterParams
{
    /// <summary>Matches the doctor's name or email.</summary>
    public string? Search { get; set; }
    public SubscriptionStatus? Status { get; set; }
}

public class AdminDemoRequestFilterParams
{
    /// <summary>Matches the name or mobile.</summary>
    public string? Search { get; set; }
    public bool? IsContacted { get; set; }
}
