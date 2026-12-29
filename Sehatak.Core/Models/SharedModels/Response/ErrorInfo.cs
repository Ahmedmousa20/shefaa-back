namespace Sehatak.Core.Models.SharedModels.Response;

public class ErrorInfo
{
    public string MessageKey { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string[]>? Details { get; set; }
}
