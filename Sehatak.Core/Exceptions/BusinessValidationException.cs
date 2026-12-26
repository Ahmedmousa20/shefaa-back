namespace Sehatak.Core.Exceptions;

public class BusinessValidationException : CustomException
{
    public BusinessValidationException(string message, string? messageKey = null)
        : base(message, 400, messageKey) { }
}
