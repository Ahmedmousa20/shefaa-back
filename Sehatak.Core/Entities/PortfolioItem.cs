using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("portfolio_items")]
public class PortfolioItem : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [Column("item_type")]
    public int ItemType { get; set; } // 0=Video, 1=Achievement, 2=Photo, 3=Review, 4=Faq

    [Column("content")]
    public string Content { get; set; } = null!; // JSON: { title, value, url, ... }

    [Column("is_published")]
    public bool IsPublished { get; set; } = true;

    [Column("sort_order")]
    public int SortOrder { get; set; }

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    [Column("last_update_date")]
    public DateTime? LastUpdateDate { get; set; }

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
