using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;

namespace QuickBite.Infrastructure.Queries;

public static class PagingExtensions
{
    /// <summary>Counts the matches, then reads one page. The query must already be sorted.</summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, PageQuery paging, CancellationToken ct)
    {
        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((paging.Page - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .ToListAsync(ct);

        return new PagedResult<T>(items, paging.Page, paging.PageSize, totalCount);
    }
}
