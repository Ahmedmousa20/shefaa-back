using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>Somebody who asked the company for a private demo. It belongs to no clinic.</summary>
[Table("demo_requests")]
public class DemoRequest : EntityBase
{
    [Column("clinic_type")]
    public int ClinicType { get; set; }

    [MaxLength(200)]
    [Column("name")]
    public string Name { get; set; } = null!;

    [MaxLength(20)]
    [Column("mobile")]
    public string Mobile { get; set; } = null!;

    [Column("contact_time")]
    public int ContactTime { get; set; }

    [MaxLength(1000)]
    [Column("note")]
    public string? Note { get; set; }

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    /// <summary>When the team marked it as answered. Null: still waiting.</summary>
    [Column("contacted_at")]
    public DateTime? ContactedAt { get; set; }
}
