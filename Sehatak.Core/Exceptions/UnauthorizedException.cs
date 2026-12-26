namespace Sehatak.Core.Exceptions;

public class UnauthorizedException : CustomException
{
    public UnauthorizedException(string message = "Unauthorized access.")
        : base(message, 401) { }
}
