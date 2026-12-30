namespace Sehatak.Core.Common;

public static class PersonName
{
    /// <summary>
    /// True when two names differ only in spaces or in letters that people write both ways: "عبد الرحمن" and "عبدالرحمن",
    /// "أحمد" and "احمد", "فاطمة" and "فاطمه", "يحيى" and "يحيي". The website compares the same way (person-name.ts).
    /// </summary>
    public static bool IsSame(string? first, string? second) => Simplify(first) == Simplify(second);

    private static string Simplify(string? name)
    {
        var letters = (name ?? string.Empty).Where(c => !char.IsWhiteSpace(c)).Select(c => c switch
        {
            'أ' or 'إ' or 'آ' => 'ا',
            'ة' => 'ه',
            'ى' => 'ي',
            _ => char.ToLowerInvariant(c)
        });
        return string.Concat(letters);
    }
}
