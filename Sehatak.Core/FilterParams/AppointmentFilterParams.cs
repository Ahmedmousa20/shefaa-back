using Sehatak.Core.Enums;

namespace Sehatak.Core.FilterParams;

public class AppointmentFilterParams : BaseFilterParams
{
    public override string Schema => "public";

    public AppointmentStatus? Status { get; set; }
    public VisitType? VisitType { get; set; }
    public BookingSource? BookingSource { get; set; }
    public DateTime? AppointmentDate { get; set; }
    public int? BranchId { get; set; }
    public string? PatientName { get; set; }
}
