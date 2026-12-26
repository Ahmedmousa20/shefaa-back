namespace Sehatak.Core.Exceptions;

public class BusinessValidationException : CustomException
{
    public BusinessValidationException(string message) : base(message, 400) { }
}
