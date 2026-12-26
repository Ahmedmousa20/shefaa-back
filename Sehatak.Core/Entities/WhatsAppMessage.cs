using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("whatsapp_messages")]
public class WhatsAppMessage : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("fk_patient_id")]
    public int? FkPatientId { get; set; }

    [Column("message_type")]
    public int MessageType { get; set; } // 0=Confirmation, 1=Reminder, 2=FollowUp, 3=Custom

    [Column("content")]
    public string? Content { get; set; }

    [Column("sent_at")]
    public DateTime? SentAt { get; set; }

    [MaxLength(50)]
    [Column("status")]
    public string Status { get; set; } = "pending";

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    [ForeignKey("FkPatientId")]
    public Patient? Patient { get; set; }
}
