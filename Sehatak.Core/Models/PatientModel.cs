using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class PatientModel
{
    public int Id { get; set; }
    public int FkDoctorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public Gender? Gender { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? PatientCode { get; set; }
    /// <summary>Null leaves the patient's choice as it is.</summary>
    public bool? WhatsappOptIn { get; set; }
    public DateTime CreationDate { get; set; }

    // Chronic diseases as simple string list
    public List<string>? ChronicDiseases { get; set; }

    // Computed. The visits are the completed appointments; a cancelled booking doesn't count as the last one.
    public int VisitsCount { get; set; }
    public DateOnly? LastBookingDate { get; set; }
}
