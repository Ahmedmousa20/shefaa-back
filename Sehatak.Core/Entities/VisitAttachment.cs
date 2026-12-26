using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("visit_attachments")]
public class VisitAttachment : EntityBase
{
    [Column("fk_visit_id")]
    public int FkVisitId { get; set; }

    [MaxLength(500)]
    [Column("file_url")]
    public string FileUrl { get; set; } = null!;

    [MaxLength(200)]
    [Column("file_name")]
    public string? FileName { get; set; }

    [MaxLength(50)]
    [Column("file_type")]
    public string? FileType { get; set; }

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("FkVisitId")]
    public Visit? Visit { get; set; }
}
