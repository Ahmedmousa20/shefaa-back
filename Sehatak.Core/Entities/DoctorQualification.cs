using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

[Table("doctor_qualifications")]
public class DoctorQualification : EntityBase
{
    [Column("fk_doctor_id")]
    public int FkDoctorId { get; set; }

    [MaxLength(500)]
    [Column("title")]
    public string Title { get; set; } = null!;

    [Column("sort_order")]
    public int SortOrder { get; set; }

    [Column("creation_date")]
    public DateTime CreationDate { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("FkDoctorId")]
    public Doctor? Doctor { get; set; }
}
