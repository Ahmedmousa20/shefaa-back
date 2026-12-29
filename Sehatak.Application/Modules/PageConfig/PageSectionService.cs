using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.PageConfig;

public class PageSectionService : GenericService<Core.Entities.PageSection, PageSectionModel, IGenericRepository<Core.Entities.PageSection>, BaseFilterParams>, IPageSectionService
{
    public PageSectionService(IGenericRepository<Core.Entities.PageSection> repository, IMapper mapper)
        : base(repository, mapper) { }

    public async Task<IEnumerable<PageSectionModel>> GetByDoctorAsync(int doctorId)
    {
        var sections = await _repository
            .FindByCondition(s => s.FkDoctorId == doctorId)
            .OrderBy(s => s.SortOrder)
            .ToListAsync();

        return _mapper.Map<IEnumerable<PageSectionModel>>(sections);
    }
}
