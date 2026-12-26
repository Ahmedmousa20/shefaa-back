namespace Sehatak.Core.Exceptions;

public class PlanLimitExceededException : BusinessValidationException
{
    public PlanLimitExceededException(string resource, int limit)
        : base($"Your current plan allows a maximum of {limit} {resource}. Please upgrade to add more.") { }

    public PlanLimitExceededException(string resource)
        : base($"You have reached your current plan's limit for {resource}. Please upgrade to add more.") { }
}
