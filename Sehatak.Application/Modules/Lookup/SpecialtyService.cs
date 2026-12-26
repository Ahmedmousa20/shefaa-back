using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Application.Generic;
using Sehatak.Core.Entities.Lookup;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Modules.Lookup;

public class SpecialtyService : GenericService<Specialty, SpecialtyModel, IGenericRepository<Specialty>, SpecialtyFilterParams>, ISpecialtyService
{
    public SpecialtyService(IGenericRepository<Specialty> repository, IMapper mapper)
        : base(repository, mapper) { }

    public async Task<IEnumerable<SpecialtyModel>> GetActiveAsync()
    {
        var items = await _repository
            .FindByCondition(x => x.IsActive)
            .OrderBy(x => x.Id)
            .ToListAsync();

        return _mapper.Map<IEnumerable<SpecialtyModel>>(items);
    }

    public override async Task<ApiResponse<SpecialtyModel>> AddAsync(SpecialtyModel dto)
    {
        await ValidateAsync(dto);
        dto.Id = 0;
        return await base.AddAsync(dto);
    }

    public override async Task<ApiResponse<SpecialtyModel>> UpdateAsync(SpecialtyModel dto)
    {
        await ValidateAsync(dto);
        return await base.UpdateAsync(dto);
    }

    protected override IQueryable<Specialty> ApplyFilters(IQueryable<Specialty> query, SpecialtyFilterParams filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Name))
        {
            var name = filter.Name.Trim().ToLower();
            query = query.Where(x => x.NameAr.Contains(name) || x.Name.ToLower().Contains(name));
        }

        if (filter.IsActive != null)
            query = query.Where(x => x.IsActive == filter.IsActive);

        return query;
    }

    private async Task ValidateAsync(SpecialtyModel dto)
    {
        dto.Name = dto.Name.Trim();
        dto.NameAr = dto.NameAr.Trim();

        var exists = await _repository
            .FindByCondition(s => s.Id != dto.Id
                && (s.NameAr == dto.NameAr || s.Name.ToLower() == dto.Name.ToLower()))
            .AnyAsync();
        if (exists)
            throw new ConflictException($"Specialty '{dto.Name}' already exists.");
    }
}
