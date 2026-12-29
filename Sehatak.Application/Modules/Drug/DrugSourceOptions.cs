namespace Sehatak.Application.Modules.Drug;

/// <summary>The "Drugs" section of the configuration.</summary>
public class DrugSourceOptions
{
    /// <summary>A CSV file on the internet that the shared list updates itself from. Empty turns the updates off.</summary>
    public string? SourceUrl { get; set; }

    public int UpdateEveryDays { get; set; } = 7;

    public bool HasSource => !string.IsNullOrWhiteSpace(SourceUrl);
}
