using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;
using Sehatak.Core.Entities.Lookup;

namespace Sehatak.Core.Entities;

[Table("doctors")]
public class Doctor : TransactionEntityBase
{
    [MaxLength(200)]
    [Column("display_name")]
    public string DisplayName { get; set; } = null!;

    [Column("fk_specialty_id")]
    public int FkSpecialtyId { get; set; }

    [MaxLength(200)]
    [Column("academic_title")]
    public string? AcademicTitle { get; set; }

    [Column("bio")]
    public string? Bio { get; set; }

    [MaxLength(500)]
    [Column("photo_url")]
    public string? PhotoUrl { get; set; }

    [Column("years_of_experience")]
    public int YearsOfExperience { get; set; }

    [MaxLength(20)]
    [Column("phone")]
    public string? Phone { get; set; }

    [MaxLength(20)]
    [Column("whatsapp")]
    public string Whatsapp { get; set; } = null!;

    [MaxLength(200)]
    [Column("email")]
    public string Email { get; set; } = null!;

    [MaxLength(500)]
    [Column("password_hash")]
    public string PasswordHash { get; set; } = null!;

    /// <summary>Access tokens issued before this moment no longer work.</summary>
    [Column("password_changed_at")]
    public DateTime? PasswordChangedAt { get; set; }

    [MaxLength(500)]
    [Column("facebook_url")]
    public string? FacebookUrl { get; set; }

    [MaxLength(500)]
    [Column("instagram_url")]
    public string? InstagramUrl { get; set; }

    [MaxLength(100)]
    [Column("slug")]
    public string Slug { get; set; } = null!;

    [Column("page_template")]
    public int PageTemplate { get; set; }

    /// <summary>The last time the public page was published. Empty on accounts older than the page editor.</summary>
    [Column("page_published_at")]
    public DateTime? PagePublishedAt { get; set; }

    [Column("whatsapp_opt_in")]
    public bool WhatsappOptIn { get; set; } = true;

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("trial_end_date")]
    public DateTime? TrialEndDate { get; set; }

    // Navigation properties
    [ForeignKey("FkSpecialtyId")]
    public Specialty? Specialty { get; set; }

    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    public ICollection<Patient> Patients { get; set; } = new List<Patient>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<Assistant> Assistants { get; set; } = new List<Assistant>();
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
    public ICollection<DoctorQualification> Qualifications { get; set; } = new List<DoctorQualification>();
    public ICollection<DoctorServiceEntity> Services { get; set; } = new List<DoctorServiceEntity>();
    public ICollection<PortfolioItem> PortfolioItems { get; set; } = new List<PortfolioItem>();
    public ICollection<PageSection> PageSections { get; set; } = new List<PageSection>();
    public ICollection<PageText> PageTexts { get; set; } = new List<PageText>();
    public ICollection<DoctorSetting> DoctorSettings { get; set; } = new List<DoctorSetting>();
    public ICollection<WhatsAppMessage> WhatsAppMessages { get; set; } = new List<WhatsAppMessage>();
    public ICollection<Referral> Referrals { get; set; } = new List<Referral>();
}
