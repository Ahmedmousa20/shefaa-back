using Sehatak.Core.Enums;

namespace Sehatak.Core.Models;

public class PortfolioItemModel
{
    public int Id { get; set; }
    public int FkDoctorId { get; set; }
    public PortfolioItemType ItemType { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreationDate { get; set; }
}
