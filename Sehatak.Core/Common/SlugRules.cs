using System.Text.RegularExpressions;

namespace Sehatak.Core.Common;

/// <summary>
/// Shape of a doctor's link: 3 to 50 lowercase letters, digits or hyphens, not starting or ending with a hyphen.
/// </summary>
public static partial class SlugRules
{
    public static bool IsValid(string? slug) => slug != null && Pattern().IsMatch(slug);

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{1,48}[a-z0-9]$")]
    private static partial Regex Pattern();
}
