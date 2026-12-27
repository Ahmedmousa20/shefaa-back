using Sehatak.Core.Enums;

namespace Sehatak.Core.Models.Admin;

public class AdminDemoRequestModel
{
    public int Id { get; set; }
    public ClinicType ClinicType { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public ContactTime ContactTime { get; set; }
    public string? Note { get; set; }
    public DateTime CreationDate { get; set; }
    public DateTime? ContactedAt { get; set; }
}
