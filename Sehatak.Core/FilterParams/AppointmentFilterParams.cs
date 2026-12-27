using Sehatak.Core.Enums;

namespace Sehatak.Core.FilterParams;

public class AppointmentFilterParams : BaseFilterParams
{
    public override string Schema => "public";

    /// <summary>Part of the patient's name or mobile number.</summary>
    public string? Search { get; set; }

    /// <summary>Any of these; empty means all.</summary>
    public List<AppointmentStatus>? Statuses { get; set; }

    /// <summary>The bookings of one patient, the newest day first.</summary>
    public int? PatientId { get; set; }

    /// <summary>First and last day, both included. With only a last day, the newest day comes first.</summary>
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }

    public VisitType? VisitType { get; set; }
    public BookingSource? BookingSource { get; set; }
    public int? BranchId { get; set; }
}
