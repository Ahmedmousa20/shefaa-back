using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Entities.Lookup;

/// <summary>
/// Price, length and limits of a plan. The admin adds and edits plans, and an edit counts at once for every doctor on the plan.
/// Id 0 is the free trial. A null limit means unlimited.
/// </summary>
[Table("subscription_plans", Schema = "lookup")]
public class SubscriptionPlanEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    [Column("id")]
    public int Id { get; set; }

    [MaxLength(100)]
    [Column("name")]
    public string Name { get; set; } = null!;

    [MaxLength(100)]
    [Column("name_ar")]
    public string NameAr { get; set; } = null!;

    /// <summary>What the doctor pays for the whole length of the plan.</summary>
    [Column("price")]
    public decimal Price { get; set; }

    /// <summary>Not used since every plan has its own length. The column stays until its removal is agreed.</summary>
    [Column("price_annual")]
    public decimal? PriceAnnual { get; set; }

    /// <summary>How long a payment lasts, with DurationUnit. Null for the trial, which has TrialDays.</summary>
    [Column("duration_value")]
    public int? DurationValue { get; set; }

    [Column("duration_unit")]
    public int? DurationUnit { get; set; } // 0=Week, 1=Month, 2=Year

    [Column("branches_limit")]
    public int? BranchesLimit { get; set; }

    [Column("assistants_limit")]
    public int? AssistantsLimit { get; set; }

    [Column("patients_limit")]
    public int? PatientsLimit { get; set; }

    [Column("whatsapp_messages_limit")]
    public int? WhatsAppMessagesLimit { get; set; }

    /// <summary>How many automation rules can be on together.</summary>
    [Column("automations_limit")]
    public int? AutomationsLimit { get; set; }

    /// <summary>How long the free trial of a new doctor is. Only the trial has it, and the admin changes it.</summary>
    [Column("trial_days")]
    public int? TrialDays { get; set; }

    [Column("sort_order")]
    public int SortOrder { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    /// <summary>When a subscription to this plan ends.</summary>
    public DateTime EndFrom(DateTime start)
    {
        if (DurationValue == null || DurationUnit == null)
            throw new InvalidOperationException($"Plan {Id} has no length.");

        var length = DurationValue.Value;
        return (PlanDurationUnit)DurationUnit switch
        {
            PlanDurationUnit.Week => start.AddDays(length * 7),
            PlanDurationUnit.Month => start.AddMonths(length),
            _ => start.AddYears(length)
        };
    }
}
