using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>A doctor confirmed that a patient of another doctor is the same person as their own patient.</summary>
[Table("shared_record_links")]
public class SharedRecordLink : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("fk_patient_id")]
    public int FkPatientId { get; set; }

    /// <summary>
    /// The patient of the other doctor. It has no foreign key, because saving refuses keys to rows of another doctor.
    /// </summary>
    [Column("other_patient_id")]
    public int OtherPatientId { get; set; }

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    [ForeignKey("FkPatientId")]
    public Patient? Patient { get; set; }
}
