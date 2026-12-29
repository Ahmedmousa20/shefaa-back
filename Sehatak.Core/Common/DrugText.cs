using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Sehatak.Core.Enums;

namespace Sehatak.Core.Common;

/// <summary>One written form for drug names, so that a search finds a drug however it is spelled.</summary>
public static class DrugText
{
    // The first one that matches wins: "oral drops for suspension" is drops
    private static readonly (DrugForm Form, Regex Words)[] FormWords =
    [
        (DrugForm.Suppository, Words("supp|suppositor(y|ies)", "لبوس|أقماع|اقماع")),
        (DrugForm.Drops, Words("drops?", "نقط|قطرة|قطره")),
        (DrugForm.Injection, Words("amps?|ampoules?|vials?|inj|injection|syringes?|pen", "حقن|أمبول|امبول|فيال")),
        (DrugForm.Spray, Words("spray|inhaler|inhalation", "بخاخ")),
        (DrugForm.Cream, Words("cream|oint|ointment|gel|lotion", "كريم|مرهم|جل|لوشن")),
        (DrugForm.Sachet, Words("sachets?", "أكياس|اكياس|كيس")),
        (DrugForm.Syrup, Words("syrup|susp|suspension|liquid", "شراب|معلق")),
        (DrugForm.Capsule, Words("caps?|capsules?", "كبسول")),
        (DrugForm.Tablet, Words("tabs?|tablets?", "قرص|أقراص|اقراص"))
    ];

    private static readonly Regex SpaceBeforeUnit = new(@"(?<=\d) (?=(mg|gm?|ml|mcg|iu|مجم|جم|مل)\b)", RegexOptions.Compiled);

    /// <summary>
    /// Lower case, 0 to 9 digits, and one way of writing the Arabic letters. An alef inside a word goes away, because
    /// the same foreign name is written with it and without it: "بانادول" and "بنادول".
    /// </summary>
    public static string Normalize(string? text)
    {
        var result = new StringBuilder();
        foreach (var typed in MobileNumber.ToLatinDigits(text ?? string.Empty).ToLowerInvariant())
        {
            var c = typed switch
            {
                'أ' or 'إ' or 'آ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                // The ones that mean something in a LIKE pattern or in BuildSearchText
                '%' or '_' or '\\' or '|' or '+' => ' ',
                _ => char.IsWhiteSpace(typed) ? ' ' : typed
            };

            var isWordStart = result.Length == 0 || result[^1] == ' ';
            var isSkipped = c == ' ' && isWordStart
                || c == 'ا' && !isWordStart
                || c == 'ـ'
                || char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark; // Arabic vowel marks
            if (!isSkipped) result.Append(c);
        }

        // "1 gm" and "1gm" are the same
        return SpaceBeforeUnit.Replace(result.ToString().TrimEnd(), string.Empty);
    }

    /// <summary>All the names in one text. "| " marks where a trade name starts.</summary>
    public static string BuildSearchText(string? nameEn, string? nameAr, string? genericName) =>
        $"| {Normalize(nameEn)} | {Normalize(nameAr)} / {Normalize(genericName)}";

    /// <summary>The form that is named in the text, like "tabs" or "شراب".</summary>
    public static DrugForm FindForm(string? text) =>
        FormWords.FirstOrDefault(f => f.Words.IsMatch(text ?? string.Empty)).Form;

    public static bool HasArabic(string text) => text.Any(c => c is >= 'ء' and <= 'ي');

    // An English word must stand alone, but "6amp" counts. An Arabic one may have more letters: "كبسولات".
    private static Regex Words(string english, string arabic) =>
        new($"(?<![a-z])({english})(?![a-z])|(?<![ء-ي])(ال)?({arabic})", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}
