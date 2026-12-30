using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class MedicalDocumentModel
{
    public int Id { get; set; }
    public int FkPatientId { get; set; }
    public int? FkAppointmentId { get; set; }
    public MedicalDocumentType DocumentType { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateOnly DocumentDate { get; set; }
    public string? Notes { get; set; }

    /// <summary>The names that uploading the files returned.</summary>
    public List<string> Files { get; set; } = [];

    // Computed
    /// <summary>Null when the doctor added it.</summary>
    public string? AssistantName { get; set; }
}
