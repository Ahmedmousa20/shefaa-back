using Sehatak.Core.Common;
using Sehatak.Core.Enums;

namespace Sehatak.Tests;

public class DrugTextTests
{
    [Theory]
    [InlineData("أوجمنتين", "اوجمنتين")]
    [InlineData("قطرة  للعين", "قطره للعين")]
    [InlineData("بَنادول ٥٠٠", "بندول 500")]
    [InlineData(" Panadol  EXTRA ", "panadol extra")]
    [InlineData("50% _x + y ", "50 x y")]
    [InlineData("بانادول", "بندول")]
    [InlineData("Augmentin 1 GM 14 tabs", "augmentin 1gm 14 tabs")]
    public void Spellings_become_one_form(string typed, string expected) => Assert.Equal(expected, DrugText.Normalize(typed));

    [Fact]
    public void Search_text_marks_where_each_name_starts() =>
        Assert.Equal("| panadol | بندول / paracetamol", DrugText.BuildSearchText("Panadol", "بنادول", "Paracetamol"));

    [Theory]
    [InlineData("panadol advance 500 mg 24 f.c.tabs", DrugForm.Tablet)]
    [InlineData("cataflam 75mg 5 supp", DrugForm.Suppository)]
    [InlineData("cataflam 15mg/ml oral drops 15 ml", DrugForm.Drops)]
    [InlineData("augmentin 457mg/5ml susp. 70 ml", DrugForm.Syrup)]
    [InlineData("cataflam 75mg/3ml 6 amp", DrugForm.Injection)]
    [InlineData("بروفين شراب", DrugForm.Syrup)]
    [InlineData("كبسولات", DrugForm.Capsule)]
    [InlineData("capozide 50 mg", DrugForm.Other)]
    [InlineData("aptamil milk 400 gm", DrugForm.Other)]
    [InlineData(null, DrugForm.Other)]
    public void The_form_is_read_from_the_name(string? name, DrugForm expected) => Assert.Equal(expected, DrugText.FindForm(name));
}
