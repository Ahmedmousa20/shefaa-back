using Microsoft.Extensions.Configuration;
using Sehatak.Application.Constants;

namespace Sehatak.Tests;

public class LimitOptionsTests
{
    [Fact]
    public void A_number_that_is_left_out_keeps_its_default()
    {
        var limits = Read("OnlineBookingsPerMobile", "8");

        Assert.Equal(8, limits.OnlineBookingsPerMobile);
        Assert.Equal(300, limits.UploadsPerDay);
        Assert.Equal(300, LimitOptions.From(new ConfigurationBuilder().Build()).UploadsPerDay);
    }

    [Fact]
    public void Zero_stops_the_start() =>
        Assert.Throws<InvalidOperationException>(() => Read("UploadsPerDay", "0"));

    private static LimitOptions Read(string name, string value) => LimitOptions.From(
        new ConfigurationBuilder().AddInMemoryCollection([new($"Limits:{name}", value)]).Build());
}
