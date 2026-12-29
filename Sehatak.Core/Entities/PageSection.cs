using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("page_sections")]
public class PageSection : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [MaxLength(50)]
    [Column("section_key")]
    public string SectionKey { get; set; } = null!; // hero, services, video, clinics, about, achievements, gallery, reviews, faq, booking

    [Column("sort_order")]
    public int SortOrder { get; set; }

    [Column("is_enabled")]
    public bool IsEnabled { get; set; } = true;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
