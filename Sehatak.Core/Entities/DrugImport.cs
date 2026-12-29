using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sehatak.Core.Entities.Base;

namespace Sehatak.Core.Entities;

/// <summary>One update of the shared drug list, from a file or from the online source.</summary>
[Table("drug_imports")]
public class DrugImport : TransactionEntityBase
{
    /// <summary>The file's name, or the address of the online source.</summary>
    [MaxLength(500)]
    [Column("source")]
    public string Source { get; set; } = null!;

    [Column("added")]
    public int Added { get; set; }

    [Column("updated")]
    public int Updated { get; set; }

    [Column("rejected")]
    public int Rejected { get; set; }
}
