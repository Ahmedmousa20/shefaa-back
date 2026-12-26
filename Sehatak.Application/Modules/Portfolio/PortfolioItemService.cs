using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.Enums;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Portfolio;

public class PortfolioItemService : GenericService<Core.Entities.PortfolioItem, PortfolioItemModel, IGenericRepository<Core.Entities.PortfolioItem>, BaseFilterParams>, IPortfolioItemService
{
    public PortfolioItemService(IGenericRepository<Core.Entities.PortfolioItem> repository, IMapper mapper)
        : base(repository, mapper) { }

    public async Task<IEnumerable<PortfolioItemModel>> GetByDoctorAndTypeAsync(int doctorId, PortfolioItemType type)
    {
        var items = await _repository
            .FindByCondition(p => p.FkDoctorId == doctorId && p.ItemType == (int)type && p.IsPublished)
            .OrderBy(p => p.SortOrder)
            .ToListAsync();

        return _mapper.Map<IEnumerable<PortfolioItemModel>>(items);
    }

    public async Task<IEnumerable<PortfolioItemModel>> GetByDoctorIdAsync(int doctorId)
    {
        var items = await _repository
            .FindByCondition(p => p.FkDoctorId == doctorId)
            .OrderBy(p => p.ItemType)
            .ThenBy(p => p.SortOrder)
            .ToListAsync();

        return _mapper.Map<IEnumerable<PortfolioItemModel>>(items);
    }
}
