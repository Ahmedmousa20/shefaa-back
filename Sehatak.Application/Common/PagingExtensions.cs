using Microsoft.EntityFrameworkCore;
using Sehatak.Core.FilterParams;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Application.Common;

public static class PagingExtensions
{
    public static async Task<PaginatedResult<T>> ToPaginatedResultAsync<T>(
        this IQueryable<T> query, PagingAndSortingParams paging)
    {
        var pageNumber = Math.Max(paging.PageNumber, 1);
        var pageSize = Math.Clamp(paging.PageSize, 1, 100);
        var totalItems = await query.CountAsync();

        return new PaginatedResult<T>
        {
            List = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(),
            PaginationInfo = new PagingInfo
            {
                CurrentPage = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
                TotalItems = totalItems
            }
        };
    }
}
