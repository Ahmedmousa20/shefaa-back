namespace Sehatak.Core.Exceptions;

public class ConflictException : CustomException
{
    public ConflictException(string message, string? messageKey = null)
        : base(message, 409, messageKey) { }
}
