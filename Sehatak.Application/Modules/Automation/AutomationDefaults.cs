using Sehatak.Core.Enums;

namespace Sehatak.Application.Modules.Automation;

/// <summary>The rules that every clinic starts with.</summary>
public static class AutomationDefaults
{
    private const string NoReply = " الرقم ده للتنبيهات بس.";

    public record Rule(string Name, AutomationTrigger Trigger, string Body, int? OffsetValue = null, AutomationOffsetUnit? OffsetUnit = null);

    /// <summary>The setting is saved once, so a clinic that deletes a starting rule doesn't get it back.</summary>
    public record Set(string SettingKey, VisitType VisitType, Rule[] Rules);

    private static readonly Rule[] Visit =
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

    private static readonly Rule[] FollowUp =
    [
        new("تأكيد استلام حجز الاستشارة", AutomationTrigger.BookingReceived,
            "أهلاً {patient}\nوصلنا طلب حجز استشارتك مع {doctor} يوم {date} الساعة {time} في {branch}.\nهنبعتلك رسالة لما العيادة تأكد الميعاد." + NoReply),
        new("تأكيد ميعاد الاستشارة", AutomationTrigger.BookingConfirmed,
            "أهلاً {patient}\nميعاد استشارتك مع {doctor} اتأكد يوم {date} الساعة {time} في {branch}.\nلو محتاج تغيّره أو تلغيه كلّم العيادة." + NoReply),
        new("تذكير قبل الاستشارة بـ ٦ ساعات", AutomationTrigger.BeforeAppointment,
            "أهلاً {patient}\nبنفكّرك بميعاد استشارتك مع {doctor} يوم {date} الساعة {time} في {branch}.\nلو مش هتقدر تيجي كلّم العيادة." + NoReply,
            6, AutomationOffsetUnit.Hour),
        new("متابعة بعد الاستشارة", AutomationTrigger.AfterVisit,
            "أهلاً {patient}\nشكرًا لزيارتك عند {doctor}.\nلو عندك سؤال عن الاستشارة كلّم العيادة." + NoReply)
    ];

    // After Visit and FollowUp, because static fields are filled in the order they are written
    public static readonly Set[] Sets =
    [
        new("automation_defaults_added", VisitType.Consultation, Visit),
        new("automation_follow_up_defaults_added", VisitType.FollowUp, FollowUp)
    ];
}
