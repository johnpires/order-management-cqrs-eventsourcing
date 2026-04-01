using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Domain.Aggregates;
using OrderManagement.Domain.Interfaces;
using OrderManagement.Infrastructure.EventSourcing;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Infrastructure.Persistence.Models;

namespace OrderManagement.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly IEventStore _eventStore;
    private readonly WriteDbContext _db;

    public OrderRepository(IEventStore eventStore, WriteDbContext db)
    {
        _eventStore = eventStore;
        _db = db;
    }

    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var events = (await _eventStore.GetEventsAsync($"Order-{id}", ct: ct)).ToList();
        if (!events.Any()) return null;

        var order = (Order)Activator.CreateInstance(typeof(Order), nonPublic: true)!;
        order.LoadFromHistory(events);
        return order;
    }

    public async Task SaveAsync(Order order, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            // 1. Salvar eventos no Event Store
            await _eventStore.AppendEventsAsync(
                $"Order-{order.Id}", order.UncommittedEvents, order.Version, ct);

            // 2. Inserir na Outbox para publicação garantida (mesma TX)
            foreach (var evt in order.UncommittedEvents)
            {
                _db.OutboxMessages.Add(new OutboxMessage
                {
                    Id = Guid.NewGuid(),
                    EventType = evt.GetType().AssemblyQualifiedName!,
                    EventData = JsonSerializer.Serialize(evt, evt.GetType()),
                    OccurredAt = evt.OccurredAt
                });
            }

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            order.MarkChangesAsCommitted();
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}
