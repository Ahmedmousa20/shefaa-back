using System.Linq.Expressions;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Application.Generic;

public interface IGenericService<TEntity, TDto, TFilter>
    where TEntity : class
    where TDto : class
    where TFilter : BaseFilterParams
{
    Task<IEnumerable<TDto>> GetAllAsync();
    Task<TDto?> GetByIdAsync(int id);
    Task<ApiResponse<TDto>> AddAsync(TDto dto);
    Task<ApiResponse<TDto>> UpdateAsync(TDto dto);
    Task<ApiResponse<bool>> DeleteAsync(int id);
    Task<PaginatedResult<TDto>> GetAllWithPagingAsync(PagingAndSortingParams pagingParams, TFilter? filter = null);
    Task<IEnumerable<TDto>> GetAllFilteredAsync(TFilter filter);
    Task<ApiResponse<bool>> AddRangeAsync(IEnumerable<TDto> dtos);
    Task<ApiResponse<bool>> UpdateRangeAsync(IEnumerable<TDto> dtos);
}
