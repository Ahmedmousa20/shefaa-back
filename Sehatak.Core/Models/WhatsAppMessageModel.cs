using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class WhatsAppMessageModel
{
    public int Id { get; set; }
    public int FkDoctorId { get; set; }
    public int? FkPatientId { get; set; }
    public WhatsAppMessageType MessageType { get; set; }
    public string? Content { get; set; }
    public DateTime? SentAt { get; set; }
    public string Status { get; set; } = "pending";
    public DateTime CreationDate { get; set; }

    // Computed
    public string? PatientName { get; set; }
    public string? AutomationRuleName { get; set; }
}
