using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>The link inside the QR code of a patient. Whoever has it reads the record without signing in.</summary>
[Table("patient_links")]
public class PatientLink : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("fk_patient_id")]
    public int FkPatientId { get; set; }

    /// <summary>Random, so it says nothing and can't be guessed. A new one stops the one before it.</summary>
    [MaxLength(64)]
    [Column("token")]
    public string Token { get; set; } = null!;

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    [ForeignKey("FkPatientId")]
    public Patient? Patient { get; set; }
}
