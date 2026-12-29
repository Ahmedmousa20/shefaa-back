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
    /// <summary>The names that uploading the pictures of a paper prescription returned.</summary>
    public List<string> Photos { get; set; } = [];
    public PrescriptionBranding BrandingType { get; set; }
    public DateTime CreationDate { get; set; }

    // Computed
    /// <summary>How many times it was changed after the end of its visit. Only in the visits of a patient.</summary>
    public int ChangesCount { get; set; }
    public string? PatientName { get; set; }
    public string? DoctorName { get; set; }
}
