using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>
/// What the doctor is still editing on the public page. Patients only see the published rows
/// (page_sections, page_texts, portfolio_items and doctors.page_template).
/// </summary>
[Table("page_drafts")]
public class PageDraft : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("content", TypeName = "jsonb")]
    public string Content { get; set; } = null!; // PageContentModel

    [Column("last_update_date")]
    public DateTime LastUpdateDate { get; set; }

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
