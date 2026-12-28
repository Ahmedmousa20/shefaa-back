using System.ComponentModel.DataAnnotations;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class AutomationRuleModel
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = null!;

    /// <summary>The rule works only for bookings of this type.</summary>
    [EnumDataType(typeof(VisitType))]
    public VisitType VisitType { get; set; }

    [EnumDataType(typeof(AutomationTrigger))]
    public AutomationTrigger Trigger { get; set; }

    public int? OffsetValue { get; set; }

    [EnumDataType(typeof(AutomationOffsetUnit))]
    public AutomationOffsetUnit? OffsetUnit { get; set; }

    [Required, MaxLength(1000)]
    public string Body { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    // Computed
    public int SentCount { get; set; }
    public WhatsAppTemplateStatus TextStatus { get; set; }
    public string? RejectionReason { get; set; }
    /// <summary>The approved text that is sent for now, when it isn't the one in Body.</summary>
    public string? LiveBody { get; set; }
}

public class AutomationRuleStateModel
{
    public bool IsActive { get; set; }
}
