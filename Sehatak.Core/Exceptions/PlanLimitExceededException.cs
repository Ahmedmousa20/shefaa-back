namespace Sehatak.Core.Exceptions;

public class PlanLimitExceededException : BusinessValidationException
{
    public PlanLimitExceededException(string resource, int limit)
        : base($"Your current plan allows a maximum of {limit} {resource}. Please upgrade to add more.", "PLAN.LIMIT_REACHED") { }

    /// <summary>The trial or the paid period is over.</summary>
    public PlanLimitExceededException()
        : base("Your subscription has ended. Choose a plan to keep adding.", "PLAN.EXPIRED") { }
}
