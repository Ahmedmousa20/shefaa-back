namespace Sehatak.Core.Models.Dashboard;

public class KpiCardModel
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? SubValue1Label { get; set; }
    public string? SubValue1 { get; set; }
    public string? SubValue2Label { get; set; }
    public string? SubValue2 { get; set; }
    public List<int>? SparklineData { get; set; }
}
