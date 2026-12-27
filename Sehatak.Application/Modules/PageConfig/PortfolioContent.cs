using System.Text.Json;
using Sehatak.Core.Entities;
using Sehatak.Core.Enums;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.PageConfig;

/// <summary>Reads and writes the JSON of portfolio_items.content.</summary>
public static class PortfolioContent
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    private record Content(string? Title, string? Text, string? Url);

    public static string Write(PortfolioEntryModel entry) =>
        JsonSerializer.Serialize(new Content(entry.Title, entry.Text, entry.Url), Options);

    public static PortfolioEntryModel Read(PortfolioItem item)
    {
        Content? content = null;
        try
        {
            content = JsonSerializer.Deserialize<Content>(item.Content, Options);
        }
        catch (JsonException)
        {
            // A row written before the page editor existed: the page skips an empty entry
        }

        return new PortfolioEntryModel
        {
            ItemType = (PortfolioItemType)item.ItemType,
            Title = content?.Title,
            Text = content?.Text,
            Url = content?.Url,
            HasConsent = item.ItemType == (int)PortfolioItemType.Review
        };
    }
}
