using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class PatientModel
{
    public int Id { get; set; }
    public int FkDoctorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public Gender? Gender { get; set; }
    public string? PatientCode { get; set; }
    public DateTime CreationDate { get; set; }

    // Chronic diseases as simple string list
    public List<string>? ChronicDiseases { get; set; }

    // Computed
    public int VisitsCount { get; set; }
    public DateTime? LastBookingDate { get; set; }
}
