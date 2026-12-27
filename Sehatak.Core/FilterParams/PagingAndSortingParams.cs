namespace Sehatak.Core.FilterParams;

public class PagingAndSortingParams
{
    private const int MaxPage = 100_000;
    private const int MaxPageSize = 200;
    private int _pageNumber = 1;
    private int _pageSize = 10;

    // Kept in range here, so no query can overflow or read a whole table
    public int PageNumber { get => _pageNumber; set => _pageNumber = Math.Clamp(value, 1, MaxPage); }
    public int PageSize { get => _pageSize; set => _pageSize = Math.Clamp(value, 1, MaxPageSize); }
    public string? OrderBy { get; set; }
    public string? SortDir { get; set; }
}
