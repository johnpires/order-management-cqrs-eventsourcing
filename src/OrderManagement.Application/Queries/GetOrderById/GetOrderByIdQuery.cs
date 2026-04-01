using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Application.Queries.GetOrderById;

public record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderDetailDto?>;

public record OrderDetailDto(
    Guid Id, string CustomerName, string CustomerEmail,
    List<OrderItemDto> Items, decimal Total, string Status,
    string? TrackingCode, DateTime CreatedAt);

public record OrderItemDto(string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);

public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDetailDto?>
{
    private readonly ReadDbContext _readDb;
    public GetOrderByIdQueryHandler(ReadDbContext readDb) => _readDb = readDb;

    public async Task<OrderDetailDto?> Handle(GetOrderByIdQuery q, CancellationToken ct)
    {
        return await _readDb.OrderDetails
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.Id == q.OrderId)
            .Select(o => new OrderDetailDto(
                o.Id, o.CustomerName, o.CustomerEmail,
                o.Items.Select(i => new OrderItemDto(
                    i.ProductName, i.Quantity, i.UnitPrice, i.Quantity * i.UnitPrice)).ToList(),
                o.Total, o.Status, o.TrackingCode, o.CreatedAt))
            .FirstOrDefaultAsync(ct);
    }
}
