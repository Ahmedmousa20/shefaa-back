namespace Sehatak.Core.Exceptions;

public class UnauthorizedException : CustomException
{
    public UnauthorizedException(string message = "Unauthorized access.", string? messageKey = null)
        : base(message, 401, messageKey) { }
}
