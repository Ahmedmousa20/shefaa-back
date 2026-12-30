using Sehatak.Application.Modules.Automation;
using Sehatak.Core.Entities;

namespace Sehatak.Tests;

public class AutomationTextTests
{
    [Fact]
    public void A_time_is_written_in_arabic()
    {
        var (message, _) = AutomationText.Fill("ميعادك الساعة {time} في العيادة", new Appointment { TimeSlot = new TimeOnly(17, 30) });

        Assert.Equal("ميعادك الساعة ٥:٣٠ م في العيادة", message);
    }

    [Fact]
    public void Without_a_time_the_message_says_by_arrival()
    {
        var (_, values) = AutomationText.Fill("ميعادك الساعة {time} في العيادة", new Appointment());

        Assert.Equal(["(حسب ترتيب الوصول)"], values);
    }
}
