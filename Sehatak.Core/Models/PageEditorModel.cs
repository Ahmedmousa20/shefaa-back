using Sehatak.Core.Enums;
using Sehatak.Core.Models.Public;

namespace Sehatak.Core.Models;

/// <summary>Everything the page editor needs to start.</summary>
public class PageEditorModel
{
    /// <summary>The draft, or the published page when there is no draft.</summary>
    public PageContentModel Content { get; set; } = new();
    public bool HasDraft { get; set; }
    public DateTime PublishedAt { get; set; }

    /// <summary>The page patients see now. The preview shows it with the draft over it.</summary>
    public PublicDoctorProfileModel Page { get; set; } = new();
}

/// <summary>What the page editor changes. The order of the lists is the order on the page.</summary>
public class PageContentModel
{
    public PageTemplate PageTemplate { get; set; }
    public List<PageContentSectionModel> PageSections { get; set; } = [];
    public PageContentTextModel PageTextAr { get; set; } = new();
    public PageContentTextModel PageTextEn { get; set; } = new();
    public List<PortfolioEntryModel> PortfolioItems { get; set; } = [];
}

public class PageContentSectionModel
{
    public string SectionKey { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
}

public class PageContentTextModel
{
    public string? Bio { get; set; }
    public string? PatientMessage { get; set; }
    public string? PatientPromise { get; set; }
}

/// <summary>
/// Video: Url and an optional Title. Achievement: Text is the number, Title what it counts.
/// Photo: Url and an optional Title. Review: Title is the patient's name. FAQ: Title is the question.
/// </summary>
public class PortfolioEntryModel
{
    public PortfolioItemType ItemType { get; set; }
    public string? Title { get; set; }
    public string? Text { get; set; }
    public string? Url { get; set; }

    /// <summary>Reviews only: the patient agreed to have it on the page.</summary>
    public bool HasConsent { get; set; }
}
