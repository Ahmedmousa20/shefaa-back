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

public class CityService : GenericService<City, CityModel, IGenericRepository<City>, CityFilterParams>, ICityService
{
    private readonly IGenericRepository<Governorate> _governorateRepo;

    public CityService(IGenericRepository<City> repository, IGenericRepository<Governorate> governorateRepo, IMapper mapper)
        : base(repository, mapper)
    {
        _governorateRepo = governorateRepo;
    }

    public async Task<IEnumerable<CityModel>> GetActiveAsync()
    {
        var items = await _repository
            .FindByCondition(x => x.IsActive)
            .OrderBy(x => x.NameAr)
            .ToListAsync();

        return _mapper.Map<IEnumerable<CityModel>>(items);
    }

    public async Task<IEnumerable<GovernorateModel>> GetGovernoratesAsync()
    {
        var governorates = await _governorateRepo.GetAll().AsNoTracking().OrderBy(g => g.Id).ToListAsync();
        return _mapper.Map<IEnumerable<GovernorateModel>>(governorates);
    }

    public override async Task<ApiResponse<CityModel>> AddAsync(CityModel dto)
    {
        await ValidateAsync(dto);
        dto.Id = 0;
        return await base.AddAsync(dto);
    }

    public override async Task<ApiResponse<CityModel>> UpdateAsync(CityModel dto)
    {
        await ValidateAsync(dto);
        return await base.UpdateAsync(dto);
    }

    protected override IQueryable<City> ApplyFilters(IQueryable<City> query, CityFilterParams filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Name))
        {
            var name = filter.Name.Trim().ToLower();
            query = query.Where(x => x.NameAr.Contains(name) || x.Name.ToLower().Contains(name));
        }

        if (filter.FkGovernorateId != null)
            query = query.Where(x => x.FkGovernorateId == filter.FkGovernorateId);

        if (filter.IsActive != null)
            query = query.Where(x => x.IsActive == filter.IsActive);

        return query;
    }

    private async Task ValidateAsync(CityModel dto)
    {
        dto.Name = dto.Name.Trim();
        dto.NameAr = dto.NameAr.Trim();

        if (dto.FkGovernorateId == null)
            throw new BusinessValidationException("Governorate is required.");

        if (!await _governorateRepo.FindByCondition(g => g.Id == dto.FkGovernorateId).AnyAsync())
            throw new NotFoundException("Governorate", dto.FkGovernorateId);

        var exists = await _repository
            .FindByCondition(c => c.Id != dto.Id && c.FkGovernorateId == dto.FkGovernorateId
                && (c.NameAr == dto.NameAr || c.Name.ToLower() == dto.Name.ToLower()))
            .AnyAsync();
        if (exists)
            throw new ConflictException($"City '{dto.Name}' already exists in this governorate.");
    }
}
