namespace Sehatak.Core.Models;

public class PageTextModel
{
    public int Id { get; set; }
    public int FkDoctorId { get; set; }
    public string Language { get; set; } = "ar";
    public string? Bio { get; set; }
    public string? PatientMessage { get; set; }
    public string? PatientPromise { get; set; }
}
