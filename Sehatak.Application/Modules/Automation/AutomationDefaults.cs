using Sehatak.Core.Enums;

namespace Sehatak.Application.Modules.Automation;

/// <summary>The rules that every clinic starts with.</summary>
public static class AutomationDefaults
{
    private const string NoReply = " الرقم ده للتنبيهات بس.";

    public record Rule(string Name, AutomationTrigger Trigger, string Body, int? OffsetValue = null, AutomationOffsetUnit? OffsetUnit = null);

    public static readonly Rule[] Rules =
    [
        new("تأكيد استلام الحجز", AutomationTrigger.BookingReceived,
            "أهلاً {patient}\nوصلنا طلب حجزك مع {doctor} يوم {date} الساعة {time} في {branch}.\nهنبعتلك رسالة لما العيادة تأكد الميعاد." + NoReply),
        new("تأكيد الحجز من العيادة", AutomationTrigger.BookingConfirmed,
            "أهلاً {patient}\nميعادك مع {doctor} اتأكد يوم {date} الساعة {time} في {branch}.\nلو محتاج تغيّره أو تلغيه كلّم العيادة." + NoReply),
        new("تذكير قبل الكشف بيوم", AutomationTrigger.BeforeAppointment,
            "أهلاً {patient}\nبنفكّرك بميعادك مع {doctor} يوم {date} الساعة {time} في {branch}.\nلو مش هتقدر تيجي كلّم العيادة." + NoReply,
            1, AutomationOffsetUnit.Day),
        new("تذكير قبل الكشف بساعتين", AutomationTrigger.BeforeAppointment,
            "أهلاً {patient}\nميعادك مع {doctor} النهارده الساعة {time} في {branch}.\nمستنيينك." + NoReply,
            2, AutomationOffsetUnit.Hour),
        new("متابعة بعد الكشف", AutomationTrigger.AfterVisit,
            "أهلاً {patient}\nشكرًا لزيارتك عند {doctor}.\nلو عندك سؤال عن الكشف كلّم العيادة." + NoReply)
    ];
}
