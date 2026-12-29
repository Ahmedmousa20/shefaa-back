using Sehatak.Application.Modules.Prescription;
using Sehatak.Core.Entities;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;

namespace Sehatak.Tests;

public class PrescriptionRulesTests
{
    private static List<PrescriptionItemModel> Items(params string[] names) =>
        names.Select(name => new PrescriptionItemModel { FkDrugId = 1, DrugName = name }).ToList();

    [Fact]
    public void A_prescription_with_no_drug_and_no_photo_is_refused()
    {
        var error = Assert.Throws<BusinessValidationException>(() => PrescriptionRules.EnsureNotEmpty(0, 0));
        Assert.Equal("PRESCRIPTION.EMPTY", error.MessageKey);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    [InlineData(2, 3)]
    public void One_drug_or_one_photo_is_enough(int items, int photos) => PrescriptionRules.EnsureNotEmpty(items, photos);

    [Fact]
    public void A_change_in_the_drug_list_leaves_the_written_name()
    {
        var drug = new Drug { Id = 1, TradeNameEn = "Panadol 500 mg" };
        var prescription = new Prescription();
        PrescriptionRules.SetItems(prescription, Items(drug.TradeNameEn), visitEnded: false);
        prescription.Items.Single().Drug = drug;

        drug.TradeNameEn = "Another name";

        Assert.Equal("Panadol 500 mg", prescription.Items.Single().DrugNameSnapshot);
    }

    [Fact]
    public void Only_the_drug_name_is_required()
    {
        var items = Items("  Panadol ");
        PrescriptionRules.Validate(items);
        Assert.Equal("Panadol", items[0].DrugName);

        Assert.Throws<BusinessValidationException>(() => PrescriptionRules.Validate(Items("  ")));
    }

    [Fact]
    public void An_edit_during_the_visit_is_not_logged()
    {
        var prescription = new Prescription();
        PrescriptionRules.SetItems(prescription, Items("A"), visitEnded: false);
        PrescriptionRules.SetItems(prescription, Items("B"), visitEnded: false);

        Assert.Empty(prescription.Changes);
        Assert.Equal("B", prescription.Items.Single().DrugNameSnapshot);
    }

    [Fact]
    public void An_edit_after_the_visit_keeps_what_was_there_before()
    {
        var prescription = new Prescription();
        PrescriptionRules.SetItems(prescription, Items("بنادول", "B"), visitEnded: false);
        PrescriptionRules.SetItems(prescription, Items("C"), visitEnded: true);

        var change = PrescriptionRules.ToModel(prescription.Changes.Single());
        Assert.Equal(["بنادول", "B"], change.Items.Select(i => i.DrugName));
        Assert.Equal("C", prescription.Items.Single().DrugNameSnapshot);
    }

    [Fact]
    public void Saving_the_same_items_after_the_visit_logs_nothing()
    {
        var prescription = new Prescription();
        PrescriptionRules.SetItems(prescription, Items("A"), visitEnded: false);
        PrescriptionRules.SetItems(prescription, Items("A"), visitEnded: true);

        Assert.Empty(prescription.Changes);
    }
}
