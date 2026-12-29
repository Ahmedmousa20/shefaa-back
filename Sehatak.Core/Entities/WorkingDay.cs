using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("working_days")]
public class WorkingDay : EntityBase
{
    [Column("fk_branch_id")]
    public int FkBranchId { get; set; }

    [Column("day_of_week")]
    public int DayOfWeek { get; set; } // 0=Saturday, 1=Sunday, ... 6=Friday

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("from_time")]
    public TimeOnly FromTime { get; set; }

    [Column("to_time")]
    public TimeOnly ToTime { get; set; }

    // Navigation
    [ForeignKey("FkBranchId")]
    public Branch? Branch { get; set; }
}
