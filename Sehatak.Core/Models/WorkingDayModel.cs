using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class WorkingDayModel
{
    public int Id { get; set; }
    public int FkBranchId { get; set; }
    public DayOfWeekAr DayOfWeek { get; set; }
    public bool IsActive { get; set; }
    public TimeSpan FromTime { get; set; }
    public TimeSpan ToTime { get; set; }
}
