using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Domain.Events;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Infrastructure.Persistence.Models;

namespace OrderManagement.Application.Projections;

public class OrderProjections
    : INotificationHandler<OrderCreatedEvent>,
      INotificationHandler<ItemAddedToOrderEvent>,
      INotificationHandler<OrderConfirmedEvent>,
      INotificationHandler<PaymentProcessedEvent>,
      INotificationHandler<OrderShippedEvent>,
      INotificationHandler<OrderCancelledEvent>
{
    private readonly ReadDbContext _readDb;
    public OrderProjections(ReadDbContext readDb) => _readDb = readDb;

    public async Task Handle(OrderCreatedEvent evt, CancellationToken ct)
    {
        if (await _readDb.OrderDetails.AnyAsync(o => o.Id == evt.OrderId, ct)) return;
        _readDb.OrderDetails.Add(new OrderDetailReadModel
        {
            Id = evt.OrderId, CustomerId = evt.CustomerId,
            CustomerName = evt.CustomerName, CustomerEmail = evt.CustomerEmail,
            Status = "Pending", Total = 0, ItemCount = 0, CreatedAt = evt.OccurredAt
        });
        await _readDb.SaveChangesAsync(ct);
    }

    public async Task Handle(ItemAddedToOrderEvent evt, CancellationToken ct)
    {
        var model = await _readDb.OrderDetails.FindAsync(new object[] { evt.OrderId }, ct);
        if (model is null) return;
        model.ItemCount++;
        model.Total += evt.Quantity * evt.UnitPrice;
        _readDb.OrderDetails.Add(new OrderItemReadModel {
            Id = Guid.NewGuid(), OrderId = evt.OrderId,
            ProductId = evt.ProductId, ProductName = evt.ProductName,
            Quantity = evt.Quantity, UnitPrice = evt.UnitPrice
        });
        await _readDb.SaveChangesAsync(ct);
    }

    public async Task Handle(OrderConfirmedEvent evt, CancellationToken ct)
    {
        await _readDb.OrderDetails.Where(o => o.Id == evt.OrderId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, "Confirmed")
                .SetProperty(o => o.ConfirmedAt, evt.OccurredAt), ct);
    }

    public async Task Handle(PaymentProcessedEvent evt, CancellationToken ct)
    {
        await _readDb.OrderDetails.Where(o => o.Id == evt.OrderId)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "Processing"), ct);
    }

    public async Task Handle(OrderShippedEvent evt, CancellationToken ct)
    {
        await _readDb.OrderDetails.Where(o => o.Id == evt.OrderId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, "Shipped")
                .SetProperty(o => o.TrackingCode, evt.TrackingCode)
                .SetProperty(o => o.ShippedAt, evt.ShippedAt), ct);
    }

    public async Task Handle(OrderCancelledEvent evt, CancellationToken ct)
    {
        await _readDb.OrderDetails.Where(o => o.Id == evt.OrderId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, "Cancelled")
                .SetProperty(o => o.CancelReason, evt.Reason)
                .SetProperty(o => o.CancelledAt, evt.OccurredAt), ct);
    }
}
