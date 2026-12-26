using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;
using Sehatak.Core.Entities.Lookup;

namespace Sehatak.Core.Entities;

[Table("branches")]
public class Branch : TransactionEntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [MaxLength(200)]
    [Column("name")]
    public string Name { get; set; } = null!;

    [MaxLength(200)]
    [Column("name_ar")]
    public string? NameAr { get; set; }

    [Column("fk_city_id")]
    public int? FkCityId { get; set; }

    [MaxLength(500)]
    [Column("address")]
    public string? Address { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("consultation_fee")]
    public decimal ConsultationFee { get; set; }

    [Column("followup_fee")]
    public decimal FollowupFee { get; set; }

    [Column("consultation_duration")]
    public int ConsultationDuration { get; set; } = 20;

    [Column("followup_duration")]
    public int FollowupDuration { get; set; } = 20;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    [ForeignKey("FkCityId")]
    public City? City { get; set; }

    public ICollection<WorkingDay> WorkingDays { get; set; } = new List<WorkingDay>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
