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

    public async Task ReorderAsync(int doctorId, List<PageSectionModel> sections)
    {
        var existing = await _repository
            .FindByCondition(s => s.FkDoctorId == doctorId)
            .ToListAsync();

        foreach (var section in sections)
        {
            var entity = existing.FirstOrDefault(e => e.SectionKey == section.SectionKey);
            if (entity != null)
            {
                entity.SortOrder = section.SortOrder;
                entity.IsEnabled = section.IsEnabled;
                _repository.Update(entity);
            }
        }

        await _repository.SaveChangesAsync();
    }

    public async Task InitializeDefaultSectionsAsync(int doctorId)
    {
        var defaultSections = new[]
        {
            ("hero", 1, true),
            ("services", 2, true),
            ("video", 3, false),
            ("clinics", 4, true),
            ("about", 5, true),
            ("achievements", 6, true),
            ("gallery", 7, true),
            ("reviews", 8, false),
            ("faq", 9, true),
            ("booking", 10, true),
        };

        foreach (var (key, order, enabled) in defaultSections)
        {
            await _repository.AddAsync(new Core.Entities.PageSection
            {
                FkDoctorId = doctorId,
                SectionKey = key,
                SortOrder = order,
                IsEnabled = enabled
            });
        }

        await _repository.SaveChangesAsync();
    }
}
