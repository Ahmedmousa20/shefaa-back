using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;

namespace Sehatak.Application.Modules.PageConfig;

public interface IPageSectionService : IGenericService<Core.Entities.PageSection, PageSectionModel, BaseFilterParams>
{
    Task<IEnumerable<PageSectionModel>> GetByDoctorAsync(int doctorId);
    Task ReorderAsync(int doctorId, List<PageSectionModel> sections);
    Task InitializeDefaultSectionsAsync(int doctorId);
}
