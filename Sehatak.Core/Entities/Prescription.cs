using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("prescriptions")]
public class Prescription : TransactionEntityBase
{
    [Column("fk_visit_id")]
    public int FkVisitId { get; set; }

    [Column("fk_patient_id")]
    public int FkPatientId { get; set; }

    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    /// <summary>The free text of prescriptions written before they had items. Nothing writes it any more.</summary>
    [Column("content")]
    public string? Content { get; set; }

    [Column("branding_type")]
    public int BrandingType { get; set; } // 0=Sehatak, 1=Doctor

    /// <summary>The file names of the pictures or PDFs of a prescription written on paper, in the clinic's medical folder.</summary>
    [Column("photos")]
    public List<string> Photos { get; set; } = [];

    // Navigation
    [ForeignKey("FkVisitId")]
    public Visit? Visit { get; set; }

    [ForeignKey("FkPatientId")]
    public Patient? Patient { get; set; }

    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    public ICollection<PrescriptionItem> Items { get; set; } = new List<PrescriptionItem>();
    public ICollection<PrescriptionChange> Changes { get; set; } = new List<PrescriptionChange>();
}
