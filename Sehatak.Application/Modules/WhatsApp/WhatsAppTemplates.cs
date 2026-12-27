using System.Globalization;
using Sehatak.Core.Enums;

namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>
/// The four templates. Their names and texts must be the same as the ones approved in WhatsApp Manager
/// (docs/WHATSAPP.md); the text here is only for the log.
/// </summary>
public static class WhatsAppTemplates
{
    public const string Language = "ar";

    private const string NoReply = " الرقم ده للتنبيهات بس.";

    private static readonly CultureInfo Arabic = CultureInfo.GetCultureInfo("ar-EG");

    public static (string Name, string Text, string[] Values) Fill(WhatsAppMessageType type, Core.Entities.Appointment appointment)
    {
        var patient = OneLine(appointment.Patient!.Name);
        var doctor = OneLine(appointment.Doctor!.DisplayName);
        var branch = OneLine(appointment.Branch!.Name);
        var day = ArabicDigits(appointment.AppointmentDate.ToString("dddd d MMMM", Arabic));
        var time = ArabicDigits(appointment.TimeSlot.ToString("h:mm", CultureInfo.InvariantCulture)) + (appointment.TimeSlot.Hour < 12 ? " ص" : " م");

        var (name, text, values) = type switch
        {
            WhatsAppMessageType.Confirmation => ("shefaa_booking_confirmed",
                "أهلاً {{1}}، ميعادك مع {{2}} اتأكد يوم {{3}} الساعة {{4}} في {{5}}. لو محتاج تغيّره أو تلغيه كلّم العيادة." + NoReply,
                new[] { patient, doctor, day, time, branch }),
            WhatsAppMessageType.Reminder => ("shefaa_reminder_day",
                "أهلاً {{1}}، بنفكّرك بميعادك مع {{2}} يوم {{3}} الساعة {{4}} في {{5}}. لو مش هتقدر تيجي كلّم العيادة." + NoReply,
                [patient, doctor, day, time, branch]),
            WhatsAppMessageType.ReminderSoon => ("shefaa_reminder_soon",
                "أهلاً {{1}}، ميعادك مع {{2}} النهارده الساعة {{3}} في {{4}}. مستنيينك." + NoReply,
                [patient, doctor, time, branch]),
            WhatsAppMessageType.FollowUp => ("shefaa_follow_up",
                "أهلاً {{1}}، شكرًا لزيارتك عند {{2}}. لو عندك سؤال عن الكشف كلّم العيادة." + NoReply,
                [patient, doctor]),
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };

        for (var i = 0; i < values.Length; i++) text = text.Replace($"{{{{{i + 1}}}}}", values[i]);
        return (name, text, values);
    }

    // Meta refuses a value with a new line, a tab or many spaces
    private static string OneLine(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string ArabicDigits(string text) =>
        string.Concat(text.Select(c => c is >= '0' and <= '9' ? (char)('٠' + (c - '0')) : c));
}
