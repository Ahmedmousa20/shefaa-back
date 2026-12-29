using System.Text.Encodings.Web;
using System.Text.Json;
using Sehatak.Core.Entities;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.Prescription;

/// <summary>What a prescription may contain, and what happens when it is changed.</summary>
public static class PrescriptionRules
{
    public const int MaxItems = 30;
    public const int MaxPhotos = 10;
    private const int MaxNameLength = 200;
    private const int MaxChoiceLength = 100;
    private const int MaxTextLength = 500;

    // Keeps the Arabic readable in the database
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Trims the texts and refuses what can't be saved.</summary>
    public static void Validate(PrescriptionModel model)
    {
        var items = model.Items;
        if (model.Photos.Count > MaxPhotos)
            throw new BusinessValidationException($"Up to {MaxPhotos} photos in one prescription.", "PRESCRIPTION.TOO_MANY_PHOTOS");
        if (items.Count > MaxItems)
            throw new BusinessValidationException($"Up to {MaxItems} drugs in one prescription.", "PRESCRIPTION.TOO_MANY");

        foreach (var item in items)
        {
            item.DrugName = Clean(item.DrugName, MaxNameLength)
                ?? throw new BusinessValidationException("Write the drug's name.", "PRESCRIPTION.DRUG_REQUIRED");
            item.Dose = Clean(item.Dose, MaxChoiceLength);
            item.Frequency = Clean(item.Frequency, MaxChoiceLength);
            item.Timing = Clean(item.Timing, MaxChoiceLength);
            item.Duration = Clean(item.Duration, MaxChoiceLength);
            item.Instructions = Clean(item.Instructions, MaxTextLength);
            item.Notes = Clean(item.Notes, MaxTextLength);
        }

        if (items.Count == 0 && model.Photos.Count == 0)
            throw new BusinessValidationException("Add a drug or a photo of the prescription.", "PRESCRIPTION.EMPTY");
    }

    /// <summary>
    /// Puts the new items and photos in the prescription. Once the visit has ended, what it had before is kept as a change.
    /// </summary>
    public static void Update(
        Core.Entities.Prescription prescription, List<PrescriptionItemModel> items, List<string> photos, bool visitEnded)
    {
        var previous = ToJson(prescription.Items.OrderBy(i => i.SortOrder).Select(ToModel));
        if (previous == ToJson(items) && prescription.Photos.SequenceEqual(photos)) return;

        if (visitEnded && (prescription.Items.Count > 0 || prescription.Photos.Count > 0))
            prescription.Changes.Add(new PrescriptionChange { PreviousItems = previous, PreviousPhotos = prescription.Photos });

        prescription.Photos = photos;
        prescription.Items.Clear();
        foreach (var item in items)
        {
            prescription.Items.Add(new PrescriptionItem
            {
                FkDrugId = item.FkDrugId,
                DrugNameSnapshot = item.DrugName,
                Dose = item.Dose,
                Frequency = item.Frequency,
                Timing = item.Timing,
                Duration = item.Duration,
                Instructions = item.Instructions,
                Notes = item.Notes,
                SortOrder = prescription.Items.Count
            });
        }
    }

    public static PrescriptionChangeModel ToModel(PrescriptionChange change) => new()
    {
        ChangedAt = change.ChangedAt,
        Items = JsonSerializer.Deserialize<List<PrescriptionItemModel>>(change.PreviousItems, Json)!,
        Photos = change.PreviousPhotos
    };

    // Without the id and the form, which say nothing about what the doctor wrote
    private static string ToJson(IEnumerable<PrescriptionItemModel> items) =>
        JsonSerializer.Serialize(items.Select(i =>
            new { i.FkDrugId, i.DrugName, i.Dose, i.Frequency, i.Timing, i.Duration, i.Instructions, i.Notes }), Json);

    private static PrescriptionItemModel ToModel(PrescriptionItem item) => new()
    {
        FkDrugId = item.FkDrugId,
        DrugName = item.DrugNameSnapshot,
        Dose = item.Dose,
        Frequency = item.Frequency,
        Timing = item.Timing,
        Duration = item.Duration,
        Instructions = item.Instructions,
        Notes = item.Notes
    };

    private static string? Clean(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();
        return text.Length <= maxLength
            ? text
            : throw new BusinessValidationException($"The text must be {maxLength} characters or fewer.", "PRESCRIPTION.TEXT_TOO_LONG");
    }
}
