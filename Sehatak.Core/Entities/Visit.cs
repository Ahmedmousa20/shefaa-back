using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("visits")]
public class Visit : TransactionEntityBase
{
    [Column("fk_appointment_id")]
    public int? FkAppointmentId { get; set; }

    [Column("fk_patient_id")]
    public int FkPatientId { get; set; }

    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("visit_date")]
    public DateTime VisitDate { get; set; } = DateTime.UtcNow;

    [Column("notes")]
    public string? Notes { get; set; }

    // Navigation
    [ForeignKey("FkAppointmentId")]
    public Appointment? Appointment { get; set; }

    [ForeignKey("FkPatientId")]
    public Patient? Patient { get; set; }

    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    public ICollection<VisitAttachment> Attachments { get; set; } = new List<VisitAttachment>();
    public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
    public ICollection<VisitRequest> Requests { get; set; } = new List<VisitRequest>();
}
