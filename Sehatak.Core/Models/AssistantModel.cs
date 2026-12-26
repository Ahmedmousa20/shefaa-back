namespace Sehatak.Core.Models;

public class AssistantModel
{
    public int Id { get; set; }
    public int FkDoctorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreationDate { get; set; }

    /// <summary>
    /// Only used on create/update. Never returned from API.
    /// </summary>
    public string? Password { get; set; }
}
