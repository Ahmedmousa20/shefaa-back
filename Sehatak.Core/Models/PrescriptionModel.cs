using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class PrescriptionModel
{
    public int Id { get; set; }
    public int FkVisitId { get; set; }
    public int FkPatientId { get; set; }
    public int FkDoctorId { get; set; }
    /// <summary>The text of a prescription from before the items. Ignored when saving.</summary>
    public string? Content { get; set; }
    public List<PrescriptionItemModel> Items { get; set; } = [];
    public PrescriptionBranding BrandingType { get; set; }
    public DateTime CreationDate { get; set; }

    // Computed
    public string? PatientName { get; set; }
    public string? DoctorName { get; set; }
}
