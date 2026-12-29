using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.PageConfig;

public class PageTextService : GenericService<Core.Entities.PageText, PageTextModel, IGenericRepository<Core.Entities.PageText>, BaseFilterParams>, IPageTextService
{
    public PageTextService(IGenericRepository<Core.Entities.PageText> repository, IMapper mapper)
        : base(repository, mapper) { }

    public async Task<PageTextModel?> GetByDoctorAndLanguageAsync(int doctorId, string language)
    {
        var text = await _repository
            .FindByCondition(t => t.FkDoctorId == doctorId && t.Language == language)
            .FirstOrDefaultAsync();

        return text == null ? null : _mapper.Map<PageTextModel>(text);
    }
}
