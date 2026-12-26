using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.PageConfig;

public interface IPageTextService : IGenericService<Core.Entities.PageText, PageTextModel, BaseFilterParams>
{
    Task<PageTextModel?> GetByDoctorAndLanguageAsync(int doctorId, string language);
    Task InitializeDefaultTextsAsync(int doctorId);
}
