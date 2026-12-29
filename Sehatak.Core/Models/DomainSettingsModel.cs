using System.ComponentModel.DataAnnotations;

namespace Sehatak.Core.Models;

public class DomainSettingsModel
{
    /// <summary>
    /// The domain the doctor asked for. It is stored only: nothing routes a custom domain to a page yet.
    /// </summary>
    [MaxLength(253)]
    public string? CustomDomain { get; set; }
}
