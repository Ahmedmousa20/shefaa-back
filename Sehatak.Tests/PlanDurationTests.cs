using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.Enums;

namespace Sehatak.Tests;

public class PlanDurationTests
{
    private static readonly DateTime Start = new(2027, 1, 31, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(2, PlanDurationUnit.Week, "2027-02-14")]
    [InlineData(1, PlanDurationUnit.Month, "2027-02-28")]
    [InlineData(6, PlanDurationUnit.Month, "2027-07-31")]
    [InlineData(2, PlanDurationUnit.Year, "2029-01-31")]
    public void A_plan_ends_after_its_length(int value, PlanDurationUnit unit, string end) =>
        Assert.Equal(DateTime.Parse(end), new SubscriptionPlanEntity { DurationValue = value, DurationUnit = (int)unit }.EndFrom(Start).Date);

    [Fact]
    public void A_plan_without_a_length_cannot_be_activated() =>
        Assert.Throws<InvalidOperationException>(() => new SubscriptionPlanEntity().EndFrom(Start));
}
