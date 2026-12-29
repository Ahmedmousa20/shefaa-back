using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("prescription_items")]
public class PrescriptionItem : EntityBase
{
    [Column("fk_prescription_id")]
    public int FkPrescriptionId { get; set; }

    [Column("fk_drug_id")]
    public int? FkDrugId { get; set; }

    /// <summary>The name as it was written. A later change in the drug list doesn't touch it.</summary>
    [MaxLength(200)]
    [Column("drug_name_snapshot")]
    public string DrugNameSnapshot { get; set; } = null!;

    [MaxLength(100)]
    [Column("dose")]
    public string? Dose { get; set; }

    [MaxLength(100)]
    [Column("frequency")]
    public string? Frequency { get; set; }

    [MaxLength(100)]
    [Column("timing")]
    public string? Timing { get; set; }

    [MaxLength(100)]
    [Column("duration")]
    public string? Duration { get; set; }

    /// <summary>The line the patient reads, made from the four choices above and then editable.</summary>
    [MaxLength(500)]
    [Column("instructions")]
    public string? Instructions { get; set; }

    [MaxLength(500)]
    [Column("notes")]
    public string? Notes { get; set; }

    [Column("sort_order")]
    public int SortOrder { get; set; }

    // Navigation
    [ForeignKey("FkPrescriptionId")]
    public Prescription? Prescription { get; set; }

    [ForeignKey("FkDrugId")]
    public Drug? Drug { get; set; }
}
