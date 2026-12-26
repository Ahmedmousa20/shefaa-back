using System.Linq.Expressions;
using System.Reflection;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Sehatak.Core.Entities.Base;
using Sehatak.Core.Exceptions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models.SharedModels.Response;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Application.Generic;

public class GenericService<TEntity, TDto, TRepository, TFilter> : IGenericService<TEntity, TDto, TFilter>
    where TEntity : class
    where TDto : class
    where TRepository : IGenericRepository<TEntity>
    where TFilter : BaseFilterParams
{
    protected readonly TRepository _repository;
    protected readonly IMapper _mapper;

    public GenericService(TRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public virtual async Task<IEnumerable<TDto>> GetAllAsync()
    {
        var entities = await _repository.GetAllAsync();
        return _mapper.Map<IEnumerable<TDto>>(entities);
    }

    public virtual async Task<TDto?> GetByIdAsync(int id)
    {
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null)
            throw new NotFoundException($"Entity with id {id} not found.");
        return _mapper.Map<TDto>(entity);
    }

    public virtual async Task<ApiResponse<TDto>> AddAsync(TDto dto)
    {
        ValidateEntityForCreation(dto);
        var entity = ConvertToEntity(dto);
        await _repository.AddAsync(entity);
        await _repository.SaveChangesAsync();
        var resultDto = _mapper.Map<TDto>(entity);
        return ApiResponse<TDto>.Success(resultDto);
    }

    public virtual async Task<ApiResponse<TDto>> UpdateAsync(TDto dto)
    {
        ValidateEntityForUpdate(dto);
        var entity = await LoadAndMapAsync(dto);
        await _repository.SaveChangesAsync();
        var resultDto = _mapper.Map<TDto>(entity);
        return ApiResponse<TDto>.Success(resultDto);
    }

    public virtual async Task<ApiResponse<bool>> DeleteAsync(int id)
    {
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null)
            throw new NotFoundException($"Entity with id {id} not found.");
        ValidateEntityForDeletion(entity);
        _repository.Remove(entity);
        await _repository.SaveChangesAsync();
        return ApiResponse<bool>.Success(true);
    }

    public virtual async Task<PaginatedResult<TDto>> GetAllWithPagingAsync(
        PagingAndSortingParams pagingParams, TFilter? filter = null)
    {
        pagingParams.PageNumber = Math.Max(pagingParams.PageNumber, 1);
        pagingParams.PageSize = Math.Clamp(pagingParams.PageSize, 1, 200);

        var query = _repository.GetAll();

        if (filter != null)
            query = ApplyFilters(query, filter);

        // Without an order the database may move rows between pages after an update
        query = string.IsNullOrEmpty(pagingParams.OrderBy)
            ? ApplySorting(query, "Id", null)
            : ApplySorting(query, pagingParams.OrderBy, pagingParams.SortDir);

        var totalItems = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalItems / (double)pagingParams.PageSize);

        var items = await query
            .Skip((pagingParams.PageNumber - 1) * pagingParams.PageSize)
            .Take(pagingParams.PageSize)
            .ToListAsync();

        var dtos = _mapper.Map<List<TDto>>(items);

        return new PaginatedResult<TDto>
        {
            List = dtos,
            PaginationInfo = new PagingInfo
            {
                CurrentPage = pagingParams.PageNumber,
                PageSize = pagingParams.PageSize,
                TotalPages = totalPages,
                TotalItems = totalItems
            }
        };
    }

    public virtual async Task<IEnumerable<TDto>> GetAllFilteredAsync(TFilter filter)
    {
        var query = _repository.GetAll();
        query = ApplyFilters(query, filter);
        var entities = await query.ToListAsync();
        return _mapper.Map<IEnumerable<TDto>>(entities);
    }

    public virtual async Task<ApiResponse<bool>> AddRangeAsync(IEnumerable<TDto> dtos)
    {
        var entities = _mapper.Map<IEnumerable<TEntity>>(dtos);
        await _repository.AddRangeAsync(entities);
        await _repository.SaveChangesAsync();
        return ApiResponse<bool>.Success(true);
    }

    public virtual async Task<ApiResponse<bool>> UpdateRangeAsync(IEnumerable<TDto> dtos)
    {
        foreach (var dto in dtos)
            await LoadAndMapAsync(dto);

        await _repository.SaveChangesAsync();
        return ApiResponse<bool>.Success(true);
    }

    /// <summary>
    /// Loads the stored entity and copies the DTO onto it, so columns the DTO doesn't carry
    /// (password hash, audit fields, concurrency version) keep their stored values.
    /// </summary>
    private async Task<TEntity> LoadAndMapAsync(TDto dto)
    {
        var id = (int)typeof(TDto).GetProperty("Id")!.GetValue(dto)!;
        var entity = await _repository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Entity with id {id} not found.");
        return _mapper.Map(dto, entity);
    }

    // ── Virtual methods for subclasses to override ──

    protected virtual IQueryable<TEntity> ApplyFilters(IQueryable<TEntity> query, TFilter filter)
    {
        // Auto-filter: match filter properties to entity properties by name
        var filterProps = typeof(TFilter).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.Name != nameof(BaseFilterParams.Schema) && p.GetValue(filter) != null);

        foreach (var filterProp in filterProps)
        {
            var entityProp = typeof(TEntity).GetProperty(filterProp.Name);
            if (entityProp == null) continue;

            var value = filterProp.GetValue(filter);
            if (value == null) continue;

            var parameter = Expression.Parameter(typeof(TEntity), "e");
            var property = Expression.Property(parameter, entityProp);

            Expression body;
            if (entityProp.PropertyType == typeof(string))
            {
                // String: use Contains (LIKE)
                var containsMethod = typeof(string).GetMethod("Contains", [typeof(string)])!;
                body = Expression.Call(property, containsMethod, Expression.Constant(value));
            }
            else
            {
                // Others: exact match
                if (value is DateTime dateTime && entityProp.PropertyType == typeof(DateOnly))
                    value = DateOnly.FromDateTime(dateTime);

                var convertedValue = Expression.Convert(Expression.Constant(value), entityProp.PropertyType);
                body = Expression.Equal(property, convertedValue);
            }

            var lambda = Expression.Lambda<Func<TEntity, bool>>(body, parameter);
            query = query.Where(lambda);
        }

        return query;
    }

    protected virtual void ValidateEntityForCreation(TDto dto) { }
    protected virtual void ValidateEntityForUpdate(TDto dto) { }
    protected virtual void ValidateEntityForDeletion(TEntity entity) { }

    protected virtual TEntity ConvertToEntity(TDto dto)
    {
        return _mapper.Map<TEntity>(dto);
    }

    private static IQueryable<TEntity> ApplySorting(IQueryable<TEntity> query, string orderBy, string? sortDir)
    {
        var property = typeof(TEntity).GetProperty(orderBy,
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

        if (property == null) return query;

        var parameter = Expression.Parameter(typeof(TEntity), "e");
        var propertyAccess = Expression.Property(parameter, property);
        var orderByExpression = Expression.Lambda(propertyAccess, parameter);

        var methodName = sortDir?.ToLower() == "desc" ? "OrderByDescending" : "OrderBy";

        var resultExpression = Expression.Call(
            typeof(Queryable), methodName,
            [typeof(TEntity), property.PropertyType],
            query.Expression, Expression.Quote(orderByExpression));

        return query.Provider.CreateQuery<TEntity>(resultExpression);
    }
}
