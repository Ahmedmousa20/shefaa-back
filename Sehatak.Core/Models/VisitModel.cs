using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class VisitModel
{
    public int Id { get; set; }

    /// <summary>Every visit belongs to one appointment, which also gives it its patient and its day.</summary>
    public int? FkAppointmentId { get; set; }
    public int FkPatientId { get; set; }
    public DateTime VisitDate { get; set; }
    public string? Notes { get; set; }

    /// <summary>Null when the doctor prescribed nothing.</summary>
    public PrescriptionModel? Prescription { get; set; }

    /// <summary>The lab tests and the scans that the doctor asked for.</summary>
    public List<VisitRequestModel> Requests { get; set; } = [];

    /// <summary>
    /// The follow-up of this visit, booked as an appointment. When saving, only its branch, day and time
    /// are read, and null cancels it.
    /// </summary>
    public AppointmentModel? FollowUp { get; set; }

    // Computed
    public VisitType VisitType { get; set; }

    // Computed, only when one visit is read
    public string? PatientName { get; set; }
    public string? PatientCode { get; set; }
    public string? DoctorName { get; set; }
    public string? BranchName { get; set; }
    public string? BranchAddress { get; set; }
}
