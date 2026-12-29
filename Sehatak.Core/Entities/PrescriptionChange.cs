using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>What a prescription said before it was changed after the end of its visit.</summary>
[Table("prescription_changes")]
public class PrescriptionChange : EntityBase
{
    [Column("fk_prescription_id")]
    public int FkPrescriptionId { get; set; }

    [Column("changed_at")]
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    /// <summary>The items before the change, as a JSON list.</summary>
    [Column("previous_items", TypeName = "jsonb")]
    public string PreviousItems { get; set; } = null!;

    [Column("previous_photos")]
    public List<string> PreviousPhotos { get; set; } = [];

    // Navigation
    [ForeignKey("FkPrescriptionId")]
    public Prescription? Prescription { get; set; }
}
