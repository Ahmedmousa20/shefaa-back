namespace Sehatak.Core.Models.SharedModels.Response;

/// <summary>
/// Generic API response wrapper. Follows scega-admin pattern.
/// </summary>
public class ApiResponse<T>
{
    public T? Data { get; set; }
    public ErrorInfo? Error { get; set; }

    public static ApiResponse<T> Success(T data) => new() { Data = data };

    public static ApiResponse<T> Fail(string messageKey, string defaultMessage, Dictionary<string, string[]>? details = null)
        => new()
        {
            Error = new ErrorInfo
            {
                MessageKey = messageKey,
                Message = defaultMessage,
                Details = details
            }
        };
}

/// <summary>
/// Non-generic API response (legacy compatibility).
/// </summary>
public class ApiResponse
{
    public int Status { get; set; }
    public string? Message { get; set; }
    public object? Data { get; set; }

    public static ApiResponse Success(object? data = null, string? message = null) => new()
    {
        Status = 200,
        Message = message ?? "Success",
        Data = data
    };

    public static ApiResponse Fail(string message, int status = 400) => new()
    {
        Status = status,
        Message = message
    };
}
