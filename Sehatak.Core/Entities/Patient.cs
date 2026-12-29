using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("patients")]
public class Patient : TransactionEntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [MaxLength(200)]
    [Column("name")]
    public string Name { get; set; } = null!;

    [MaxLength(20)]
    [Column("mobile")]
    public string Mobile { get; set; } = null!;

    [Column("gender")]
    public int? Gender { get; set; } // 0=Male, 1=Female

    [Column("birth_date")]
    public DateOnly? BirthDate { get; set; }

    [MaxLength(20)]
    [Column("patient_code")]
    public string? PatientCode { get; set; }

    /// <summary>The patient agreed to receive WhatsApp messages from the clinic. Nothing is sent without it.</summary>
    [Column("whatsapp_opt_in")]
    public bool WhatsappOptIn { get; set; }

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }

    public ICollection<PatientChronicDisease> ChronicDiseases { get; set; } = new List<PatientChronicDisease>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
    public ICollection<PatientCharge> Charges { get; set; } = new List<PatientCharge>();
}
