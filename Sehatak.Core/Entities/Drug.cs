using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>A drug that prescriptions suggest: from the shared list, or added by one doctor for themselves.</summary>
[Table("drugs")]
public class Drug : TransactionEntityBase
{
    /// <summary>Null for the shared list, which only the admin changes.</summary>
    [Column("fk_doctor_id")]
    public int? FkDoctorId { get; set; }

    [MaxLength(200)]
    [Column("trade_name_en")]
    public string? TradeNameEn { get; set; }

    [MaxLength(200)]
    [Column("trade_name_ar")]
    public string? TradeNameAr { get; set; }

    [MaxLength(1000)]
    [Column("generic_name")]
    public string? GenericName { get; set; }

    [Column("form")]
    public int Form { get; set; }

    [MaxLength(100)]
    [Column("strength")]
    public string? Strength { get; set; }

    [MaxLength(200)]
    [Column("manufacturer")]
    public string? Manufacturer { get; set; }

    /// <summary>The names as DrugText writes them, so that one LIKE finds any of them.</summary>
    [Column("search_text")]
    public string SearchText { get; set; } = null!;

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
