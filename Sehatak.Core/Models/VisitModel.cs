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

    // Computed, only when one visit is read
    public string? PatientName { get; set; }
    public string? PatientCode { get; set; }
    public string? DoctorName { get; set; }
    public string? BranchName { get; set; }
    public string? BranchAddress { get; set; }
}
