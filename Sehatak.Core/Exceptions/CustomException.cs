namespace Sehatak.Core.Exceptions;

/// <summary>
/// Base exception for all application-specific exceptions.
/// Maps to an HTTP status code for the global exception handler.
/// </summary>
public class CustomException : Exception
{
    public int StatusCode { get; }

    public CustomException(string message, int statusCode = 500) : base(message)
    {
        StatusCode = statusCode;
    }
}
