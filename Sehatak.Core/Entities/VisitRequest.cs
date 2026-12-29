using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>A lab test or a scan that the doctor asked for.</summary>
[Table("visit_requests")]
public class VisitRequest : EntityBase
{
    [Column("fk_visit_id")]
    public int FkVisitId { get; set; }

    [Column("request_type")]
    public int RequestType { get; set; } // 0=Lab, 1=Radiology

    [MaxLength(200)]
    [Column("name")]
    public string Name { get; set; } = null!;

    [Column("sort_order")]
    public int SortOrder { get; set; }

    // Navigation
    [ForeignKey("FkVisitId")]
    public Visit? Visit { get; set; }
}
