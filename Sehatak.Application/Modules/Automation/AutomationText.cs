using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Sehatak.Core.Common;
using Sehatak.Core.Exceptions;

namespace Sehatak.Application.Modules.Automation;

/// <summary>The text of a rule: its variables, the form that Meta takes, and the message of one booking.</summary>
public static partial class AutomationText
{
    // The same names and order as VARIABLES in the automation dialog
    private static readonly Dictionary<string, string> Examples = new()
    {
        ["patient"] = "سارة محمود",
        ["doctor"] = "د. أحمد علي",
        ["date"] = "الأربعاء ٣٠ ديسمبر",
        ["time"] = "٢:٠٠ م",
        ["branch"] = "فرع الدقي",
        ["fee"] = "٣٠٠ جنيه"
    };

    private static readonly CultureInfo Arabic = CultureInfo.GetCultureInfo("ar-EG");

    /// <summary>Cleans a text and refuses what Meta always refuses.</summary>
    public static string Normalize(string text)
    {
        text = ManyLines().Replace(text.Replace("\r\n", "\n").Trim(), "\n\n");
        var withoutVariables = Variable().Replace(text, m => Examples.ContainsKey(m.Groups[1].Value) ? " " : m.Value);
        if (withoutVariables.Contains('{') || withoutVariables.Contains('}'))
            throw new BusinessValidationException("The text has an unknown variable.", "AUTOMATION.UNKNOWN_VARIABLE");
        if (!withoutVariables.Any(char.IsLetter))
            throw new BusinessValidationException("Write a text beside the variables.", "AUTOMATION.TEXT_REQUIRED");
        if (VariableAtEdge().IsMatch(text))
            throw new BusinessValidationException("The text can't start or end with a variable.", "AUTOMATION.VARIABLE_AT_EDGE");
        return text;
    }

    /// <summary>The wording as Meta takes it, with a number for each variable.</summary>
    public static (string Name, string Body, string Examples) ToTemplate(string text)
    {
        var examples = new List<string>();
        var body = Variable().Replace(text, m =>
        {
            examples.Add(Examples[m.Groups[1].Value]);
            return $"{{{{{examples.Count}}}}}";
        });
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(body)));
        return ($"shefaa_{hash[..24]}", body, string.Join('\n', examples));
    }

    /// <summary>The message of one booking, and the values of its variables in order.</summary>
    public static (string Message, List<string> Values) Fill(string text, Core.Entities.Appointment appointment)
    {
        var values = new List<string>();
        var message = Variable().Replace(text, m =>
        {
            values.Add(ValueOf(m.Groups[1].Value, appointment));
            return values[^1];
        });
        return (message, values);
    }

    private static string ValueOf(string variable, Core.Entities.Appointment appointment) => variable switch
    {
        "patient" => OneLine(appointment.Patient!.Name),
        "doctor" => OneLine(appointment.Doctor!.DisplayName),
        "date" => ArabicDigits(appointment.AppointmentDate.ToString("dddd d MMMM", Arabic)),
        "time" => TimeOf(appointment.TimeSlot),
        "branch" => OneLine(appointment.Branch!.Name),
        "fee" => ArabicDigits((appointment.FeeAmount ?? 0).ToString("0.##", CultureInfo.InvariantCulture)) + " جنيه",
        _ => throw new ArgumentOutOfRangeException(nameof(variable))
    };

    // Meta doesn't take an empty value
    private static string TimeOf(TimeOnly? time) => time is { } slot
        ? ArabicDigits(slot.ToString("h:mm", CultureInfo.InvariantCulture)) + (slot.Hour < 12 ? " ص" : " م")
        : "(حسب ترتيب الوصول)";

    // Meta refuses a value with a new line, a tab or many spaces
    private static string OneLine(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string ArabicDigits(string text) =>
        string.Concat(text.Select(c => c is >= '0' and <= '9' ? (char)('٠' + (c - '0')) : c));

    [GeneratedRegex(@"\{([a-z]+)\}")]
    private static partial Regex Variable();

    [GeneratedRegex(@"\n\s*\n\s*\n+")]
    private static partial Regex ManyLines();

    // A full stop after the last variable isn't enough of a text
    [GeneratedRegex(@"^[^\p{L}\p{N}{]*\{|\}[^\p{L}\p{N}]*$")]
    private static partial Regex VariableAtEdge();
}
