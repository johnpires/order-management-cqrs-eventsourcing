using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Application.Queries.ListOrders;

public record ListOrdersQuery(
    Guid? CustomerId = null, string? Status = null,
    int Page = 1, int PageSize = 20
) : IRequest<PagedResult<OrderSummaryDto>>;

public record OrderSummaryDto(
    Guid Id, string CustomerName, decimal Total, string Status, int ItemCount, DateTime CreatedAt);

public record PagedResult<T>(List<T> Items, int Total, int Page, int PageSize, int TotalPages);

public class ListOrdersQueryHandler : IRequestHandler<ListOrdersQuery, PagedResult<OrderSummaryDto>>
{
    private readonly ReadDbContext _readDb;
    public ListOrdersQueryHandler(ReadDbContext readDb) => _readDb = readDb;

    public async Task<PagedResult<OrderSummaryDto>> Handle(ListOrdersQuery q, CancellationToken ct)
    {
        var query = _readDb.OrderDetails.AsNoTracking().AsQueryable();

        if (q.CustomerId.HasValue) query = query.Where(o => o.CustomerId == q.CustomerId);
        if (!string.IsNullOrEmpty(q.Status)) query = query.Where(o => o.Status == q.Status);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(o => new OrderSummaryDto(
                o.Id, o.CustomerName, o.Total, o.Status, o.ItemCount, o.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<OrderSummaryDto>(
            items, total, q.Page, q.PageSize, (int)Math.Ceiling((double)total / q.PageSize));
    }
}
