using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.PageConfig;

public interface IPageEditorService
{
    Task<PageEditorModel> GetAsync(int doctorId);

    /// <summary>Keeps the changes for the doctor only.</summary>
    Task<PageEditorModel> SaveDraftAsync(int doctorId, PageContentModel content);

    /// <summary>Puts the content on the public page and removes the draft.</summary>
    Task<PageEditorModel> PublishAsync(int doctorId, PageContentModel content);

    Task<string> SavePhotoAsync(int doctorId, Stream content);
}
