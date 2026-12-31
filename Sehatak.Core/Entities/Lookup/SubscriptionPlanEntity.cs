using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sehatak.Core.Entities.Lookup;

/// <summary>
/// Prices and limits of a plan. The id is the value of the SubscriptionPlan enum. A null limit means unlimited.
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

    [Column("price_monthly")]
    public decimal PriceMonthly { get; set; }

    [Column("price_annual")]
    public decimal? PriceAnnual { get; set; }

    [Column("branches_limit")]
    public int? BranchesLimit { get; set; }

    [Column("assistants_limit")]
    public int? AssistantsLimit { get; set; }

    [Column("patients_limit")]
    public int? PatientsLimit { get; set; }

    [Column("whatsapp_messages_limit")]
    public int? WhatsAppMessagesLimit { get; set; }

    /// <summary>How long the free trial of a new doctor is. Only the trial has it, and the admin changes it.</summary>
    [Column("trial_days")]
    public int? TrialDays { get; set; }

    [Column("sort_order")]
    public int SortOrder { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;
}
