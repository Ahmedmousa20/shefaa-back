using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("doctor_settings")]
public class DoctorSetting : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [MaxLength(100)]
    [Column("setting_key")]
    public string SettingKey { get; set; } = null!;

    [Column("setting_value")]
    public string? SettingValue { get; set; }

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
