namespace Sehatak.Core.Models;

public class VisitModel
{
    public int Id { get; set; }
    public int? FkAppointmentId { get; set; }
    public int FkPatientId { get; set; }
    public int FkDoctorId { get; set; }
    public DateTime VisitDate { get; set; }
    public string? Notes { get; set; }
    public DateTime CreationDate { get; set; }

    // Computed
    public string? PatientName { get; set; }
    public List<string>? AttachmentUrls { get; set; }
}
