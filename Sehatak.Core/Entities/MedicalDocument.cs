using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>A paper that a patient brought, such as a lab result or a scan, with its pictures or PDFs.</summary>
[Table("medical_documents")]
public class MedicalDocument : TransactionEntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("fk_patient_id")]
    public int FkPatientId { get; set; }

    /// <summary>The booking that it belongs to, if any.</summary>
    [Column("fk_appointment_id")]
    public int? FkAppointmentId { get; set; }

    /// <summary>The assistant who added it. Null when the doctor did.</summary>
    [Column("fk_assistant_id")]
    public int? FkAssistantId { get; set; }

    [Column("document_type")]
    public int DocumentType { get; set; } // 0=Prescription, 1=Lab, 2=Radiology, 3=Report, 4=Other

    [MaxLength(200)]
    [Column("title")]
    public string Title { get; set; } = null!;

    [Column("document_date")]
    public DateOnly DocumentDate { get; set; }

    [MaxLength(500)]
    [Column("notes")]
    public string? Notes { get; set; }

    /// <summary>The names of its files in the clinic's documents folder.</summary>
    [Column("files")]
    public List<string> Files { get; set; } = [];

    /// <summary>A deleted document is hidden, and its row and files are kept.</summary>
    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    [ForeignKey("FkPatientId")]
    public Patient? Patient { get; set; }

    [ForeignKey("FkAppointmentId")]
    public Appointment? Appointment { get; set; }

    [ForeignKey("FkAssistantId")]
    public Assistant? Assistant { get; set; }
}
