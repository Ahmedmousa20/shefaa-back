using System.Text;
using System.Text.RegularExpressions;

namespace Sehatak.Core.Common;

/// <summary>
/// One written form per number, so the same patient isn't stored twice.
/// Egyptian numbers become 01xxxxxxxxx, others keep their country code: +966xxxxxxxxx.
/// </summary>
public static partial class MobileNumber
{
    public static bool TryNormalize(string? input, out string mobile)
    {
        var digits = new StringBuilder();
        foreach (var c in (input ?? string.Empty).Trim())
        {
            if (char.IsDigit(c)) digits.Append((int)char.GetNumericValue(c)); // Arabic-Indic digits too
            else if (c == '+' && digits.Length == 0) digits.Append('+');
            else if (c is not (' ' or '-' or '(' or ')')) { mobile = string.Empty; return false; }
        }

        mobile = digits.ToString();
        if (mobile.StartsWith("00")) mobile = "+" + mobile[2..];
        if (mobile.StartsWith("+20")) mobile = "0" + mobile[3..].TrimStart('0');

        return Egyptian().IsMatch(mobile) || International().IsMatch(mobile);
    }

    /// <summary>A saved number with its country code and no plus: 201xxxxxxxxx.</summary>
    public static string ToInternational(string mobile) => mobile.StartsWith('+') ? mobile[1..] : "2" + mobile;

    /// <summary>Text typed with an Arabic keyboard, with its digits as 0 to 9.</summary>
    public static string ToLatinDigits(string text) =>
        string.Concat(text.Select(c => char.IsDigit(c) ? (char)('0' + (int)char.GetNumericValue(c)) : c));

    [GeneratedRegex("^01[0125][0-9]{8}$")]
    private static partial Regex Egyptian();

    [GeneratedRegex("^\\+[1-9][0-9]{7,14}$")]
    private static partial Regex International();
}
