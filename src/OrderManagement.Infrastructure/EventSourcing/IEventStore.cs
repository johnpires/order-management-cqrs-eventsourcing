using OrderManagement.Domain.Abstractions;

namespace OrderManagement.Infrastructure.EventSourcing;

public interface IEventStore
{
    Task AppendEventsAsync(
        string streamName, IEnumerable<DomainEvent> events,
        long expectedVersion, CancellationToken ct = default);

    Task<IEnumerable<DomainEvent>> GetEventsAsync(
        string streamName, long fromVersion = 0, CancellationToken ct = default);
}
