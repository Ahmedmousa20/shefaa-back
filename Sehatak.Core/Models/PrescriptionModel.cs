using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class PrescriptionModel
{
    public int Id { get; set; }
    public int FkVisitId { get; set; }
    public int FkPatientId { get; set; }
    public int FkDoctorId { get; set; }
    public string Content { get; set; } = string.Empty;
    public PrescriptionBranding BrandingType { get; set; }
    public DateTime CreationDate { get; set; }

    // Computed
    public string? PatientName { get; set; }
    public string? DoctorName { get; set; }
}
