using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>
/// A doctor opened the record that a patient has with another doctor. Rows are only added. The patients have no
/// foreign keys, so the row stays when a patient is deleted.
/// </summary>
[Table("shared_record_views")]
public class SharedRecordView : EntityBase
{
    /// <summary>The doctor who opened it.</summary>
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("patient_id")]
    public int PatientId { get; set; }

    [Column("other_patient_id")]
    public int OtherPatientId { get; set; }

    [Column("viewed_at")]
    public DateTime ViewedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
