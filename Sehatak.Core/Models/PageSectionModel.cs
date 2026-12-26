namespace Sehatak.Core.Models;

public class PageSectionModel
{
    public int Id { get; set; }
    public int FkDoctorId { get; set; }
    public string SectionKey { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsEnabled { get; set; }
}
