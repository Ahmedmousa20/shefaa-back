using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Entities;

[Table("whatsapp_messages")]
public class WhatsAppMessage : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("fk_patient_id")]
    public int? FkPatientId { get; set; }

    [Column("fk_appointment_id")]
    public int? FkAppointmentId { get; set; }

    [Column("fk_automation_rule_id")]
    public int? FkAutomationRuleId { get; set; }

    /// <summary>The time of the booking that the message is about, in UTC.</summary>
    [Column("appointment_at")]
    public DateTime? AppointmentAt { get; set; }

    [Column("message_type")]
    public int MessageType { get; set; } // 0=Confirmation, 1=Reminder, 2=FollowUp, 3=Custom, 4=Received

    [Column("content")]
    public string? Content { get; set; }

    [Column("sent_at")]
    public DateTime? SentAt { get; set; }

    [MaxLength(50)]
    [Column("status")]
    public string Status { get; set; } = WhatsAppMessageStatus.Pending;

    [MaxLength(200)]
    [Column("provider_message_id")]
    public string? ProviderMessageId { get; set; }

    [MaxLength(200)]
    [Column("error")]
    public string? Error { get; set; }

    /// <summary>
    /// When the clinic cleared its log. The text is gone, and the row stays without it: it counts in the plan's
    /// monthly messages, and it stops the same reminder from going out twice.
    /// </summary>
    [Column("cleared_at")]
    public DateTime? ClearedAt { get; set; }

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    [ForeignKey("FkPatientId")]
    public Patient? Patient { get; set; }

    [ForeignKey("FkAppointmentId")]
    public Appointment? Appointment { get; set; }

    [ForeignKey("FkAutomationRuleId")]
    public AutomationRule? AutomationRule { get; set; }
}
