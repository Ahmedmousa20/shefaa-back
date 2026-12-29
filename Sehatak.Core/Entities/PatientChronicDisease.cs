using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("patient_chronic_diseases")]
public class PatientChronicDisease : EntityBase
{
    [Column("fk_patient_id")]
    public int FkPatientId { get; set; }

    [MaxLength(300)]
    [Column("disease_name")]
    public string DiseaseName { get; set; } = null!;

    // Navigation
    [ForeignKey("FkPatientId")]
    public Patient? Patient { get; set; }
}
