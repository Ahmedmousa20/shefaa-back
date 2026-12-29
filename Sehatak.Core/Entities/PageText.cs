using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("page_texts")]
public class PageText : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [MaxLength(5)]
    [Column("language")]
    public string Language { get; set; } = "ar"; // ar, en

    [MaxLength(160)]
    [Column("bio")]
    public string? Bio { get; set; }

    [Column("patient_message")]
    public string? PatientMessage { get; set; } // max 600 chars (app-enforced)

    [Column("patient_promise")]
    public string? PatientPromise { get; set; } // max 600 chars (app-enforced)

    [Column("last_update_date")]
    public DateTime? LastUpdateDate { get; set; }

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
