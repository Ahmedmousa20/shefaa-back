using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sehatak.Core.Entities.Base;

public class TransactionEntityBase
{
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("creation_date")]
    public DateTime CreationDate { get; set; }

    [Column("creation_user_id")]
    public int? CreationUserId { get; set; }

    [Column("last_update_date")]
    public DateTime? LastUpdateDate { get; set; }

    [Column("last_update_user_id")]
    public int? LastUpdateUserId { get; set; }

    // Maps to PostgreSQL's built-in "xmin" column, which the server updates on every write.
    [Timestamp]
    [Column("xmin")]
    public uint ConcurrencyVersion { get; set; }
}
