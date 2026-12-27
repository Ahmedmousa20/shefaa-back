using System.Text.RegularExpressions;
using Sehatak.Core.Common;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.PageConfig;

/// <summary>Cleans the content of a page and refuses what the page can't show.</summary>
public static partial class PageContentRules
{
    private const int MaxBioLength = 160;
    private const int MaxMessageLength = 600;
    private const int MaxTitleLength = 200;
    private const int MaxTextLength = 1000;
    private const int MaxAchievementLength = 20;
    private const int MaxItemsPerType = 20;

    /// <summary>The folder a doctor's portfolio photos are saved in, below the uploads folder.</summary>
    public static string PhotoFolder(int doctorId) => $"portfolio/{doctorId}";

    public static PageContentModel Clean(PageContentModel content, int doctorId)
    {
        if (!Enum.IsDefined(content.PageTemplate))
            throw new BusinessValidationException("Choose one of the templates.", "PROFILE_PAGE.INVALID_TEMPLATE");

        return new PageContentModel
        {
            PageTemplate = content.PageTemplate,
            PageSections = CleanSections(content.PageSections),
            PageTextAr = CleanText(content.PageTextAr),
            PageTextEn = CleanText(content.PageTextEn),
            PortfolioItems = CleanPortfolio(content.PortfolioItems, doctorId)
        };
    }

    private static List<PageContentSectionModel> CleanSections(List<PageContentSectionModel>? sections)
    {
        var keys = sections?.Select(s => s?.SectionKey ?? string.Empty).ToHashSet() ?? [];
        if (sections?.Count != PageSectionKeys.All.Length || !keys.SetEquals(PageSectionKeys.All))
            throw new BusinessValidationException("Send every section of the page once.", "PROFILE_PAGE.INVALID_SECTIONS");
        if (sections.Any(s => !s.IsEnabled && PageSectionKeys.IsRequired(s.SectionKey)))
            throw new BusinessValidationException("The top of the page and the booking can't be hidden.", "PROFILE_PAGE.SECTION_REQUIRED");

        return sections.Select(s => new PageContentSectionModel { SectionKey = s.SectionKey, IsEnabled = s.IsEnabled }).ToList();
    }

    private static PageContentTextModel CleanText(PageContentTextModel? text) => new()
    {
        Bio = Optional(text?.Bio, MaxBioLength),
        PatientMessage = Optional(text?.PatientMessage, MaxMessageLength),
        PatientPromise = Optional(text?.PatientPromise, MaxMessageLength)
    };

    private static List<PortfolioEntryModel> CleanPortfolio(List<PortfolioEntryModel>? items, int doctorId)
    {
        items ??= [];
        if (items.Any(i => i is null))
            throw new BusinessValidationException("Fill in the entry.", "PROFILE_PAGE.ITEM_INCOMPLETE");
        if (items.GroupBy(i => i.ItemType).Any(group => group.Count() > MaxItemsPerType))
            throw new BusinessValidationException($"Up to {MaxItemsPerType} of each kind.", "PROFILE_PAGE.TOO_MANY_ITEMS");

        return items.Select(item => CleanItem(item, doctorId)).OrderBy(i => i.ItemType).ToList();
    }

    private static PortfolioEntryModel CleanItem(PortfolioEntryModel item, int doctorId)
    {
        var clean = new PortfolioEntryModel { ItemType = item.ItemType };
        switch (item.ItemType)
        {
            case PortfolioItemType.Video:
                clean.Title = Optional(item.Title, MaxTitleLength);
                clean.Url = Required(item.Url, MaxTitleLength);
                if (!VideoUrl().IsMatch(clean.Url))
                    throw new BusinessValidationException("Use a YouTube or Vimeo link.", "PROFILE_PAGE.INVALID_VIDEO");
                break;
            case PortfolioItemType.Photo:
                clean.Title = Optional(item.Title, MaxTitleLength);
                clean.Url = Required(item.Url, MaxTitleLength);
                // Only a photo this doctor uploaded, never an outside address
                if (!clean.Url.StartsWith($"/uploads/{PhotoFolder(doctorId)}/", StringComparison.Ordinal) || !FileName().IsMatch(clean.Url))
                    throw new BusinessValidationException("Upload the photo first.", "PROFILE_PAGE.INVALID_PHOTO");
                break;
            case PortfolioItemType.Achievement:
                clean.Title = Required(item.Title, MaxTitleLength);
                clean.Text = Required(item.Text, MaxAchievementLength);
                break;
            case PortfolioItemType.Review:
                clean.Title = Required(item.Title, MaxTitleLength);
                clean.Text = Required(item.Text, MaxTextLength);
                clean.HasConsent = item.HasConsent
                    ? true
                    : throw new BusinessValidationException("A review needs the patient's consent.", "PROFILE_PAGE.CONSENT_REQUIRED");
                break;
            case PortfolioItemType.Faq:
                clean.Title = Required(item.Title, MaxTitleLength);
                clean.Text = Required(item.Text, MaxTextLength);
                break;
            default:
                throw new BusinessValidationException("Unknown kind of entry.", "PROFILE_PAGE.ITEM_INCOMPLETE");
        }
        return clean;
    }

    private static string Required(string? text, int maxLength) =>
        Optional(text, maxLength)
        ?? throw new BusinessValidationException("Fill in the entry.", "PROFILE_PAGE.ITEM_INCOMPLETE");

    private static string? Optional(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim().ReplaceLineEndings("\n");
        return text.Length <= maxLength
            ? text
            : throw new BusinessValidationException($"The text is longer than {maxLength} characters.", "SETTINGS.TEXT_TOO_LONG");
    }

    // The page turns these into an embedded player. The same shapes are in utils/video-url.ts.
    [GeneratedRegex(@"^https://((www\.|m\.)?youtube\.com/(watch\?(\S*&)?v=|shorts/|embed/|live/)[\w-]{11}|youtu\.be/[\w-]{11}|(www\.)?vimeo\.com/\d{6,12})([?&/#]\S*)?$")]
    private static partial Regex VideoUrl();

    [GeneratedRegex(@"/[0-9a-f]{32}\.(jpg|png|webp)$")]
    private static partial Regex FileName();
}
