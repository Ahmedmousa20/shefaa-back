namespace Sehatak.Core.Exceptions;

/// <summary>
/// Base exception for all application-specific exceptions.
/// Maps to an HTTP status code for the global exception handler.
/// </summary>
public class CustomException : Exception
{
    public int StatusCode { get; }

    /// <summary>Translation key the frontend shows. Null means the default key for the status code.</summary>
    public string? MessageKey { get; }

    public CustomException(string message, int statusCode = 500, string? messageKey = null) : base(message)
    {
        StatusCode = statusCode;
        MessageKey = messageKey;
    }
}
