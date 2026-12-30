using Sehatak.Core.Common;

namespace Sehatak.Tests;

public class PersonNameTests
{
    [Theory]
    [InlineData("عبد الرحمن", "عبدالرحمن")]
    [InlineData("  أحمد   علي ", "احمد علي")]
    [InlineData("فاطمة", "فاطمه")]
    [InlineData("يحيى", "يحيي")]
    [InlineData("إسراء آدم", "اسراء ادم")]
    [InlineData("Mona Ali", "mona ali")]
    public void Spaces_and_spellings_are_the_same_name(string first, string second) => Assert.True(PersonName.IsSame(first, second));

    [Theory]
    [InlineData("احمد", "ااحمد")]
    [InlineData("احمد", "منى")]
    [InlineData("احمد", "احمد علي")]
    public void Any_other_letter_is_another_name(string first, string second) => Assert.False(PersonName.IsSame(first, second));
}
