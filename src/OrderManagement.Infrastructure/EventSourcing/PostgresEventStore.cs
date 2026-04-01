using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Domain.Abstractions;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Infrastructure.Persistence.Models;

namespace OrderManagement.Infrastructure.EventSourcing;

public class PostgresEventStore : IEventStore
{
    private readonly WriteDbContext _db;

    public PostgresEventStore(WriteDbContext db) => _db = db;

    public async Task AppendEventsAsync(
        string streamName, IEnumerable<DomainEvent> events,
        long expectedVersion, CancellationToken ct = default)
    {
        var (streamType, streamId) = ParseStreamName(streamName);

        var currentVersion = await _db.DomainEvents
            .Where(e => e.StreamId == streamId)
            .MaxAsync(e => (long?)e.Version, ct) ?? -1;

        if (currentVersion != expectedVersion)
            throw new InvalidOperationException(
                $"Optimistic concurrency conflict on {streamName}. " +
                $"Expected version {expectedVersion}, current {currentVersion}.");

        var version = expectedVersion;
        foreach (var domainEvent in events)
        {
            version++;
            _db.DomainEvents.Add(new StoredEvent
            {
                Id = Guid.NewGuid(),
                StreamId = streamId,
                StreamType = streamType,
                EventType = domainEvent.GetType().AssemblyQualifiedName!,
                EventData = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
                Metadata = JsonSerializer.Serialize(new { domainEvent.OccurredAt }),
                Version = version,
                OccurredAt = domainEvent.OccurredAt
            });
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<IEnumerable<DomainEvent>> GetEventsAsync(
        string streamName, long fromVersion = 0, CancellationToken ct = default)
    {
        var (_, streamId) = ParseStreamName(streamName);

        var stored = await _db.DomainEvents
            .Where(e => e.StreamId == streamId && e.Version >= fromVersion)
            .OrderBy(e => e.Version)
            .AsNoTracking()
            .ToListAsync(ct);

        return stored
            .Select(DeserializeEvent)
            .Where(e => e is not null)
            .Cast<DomainEvent>();
    }

    private DomainEvent? DeserializeEvent(StoredEvent stored)
    {
        var clrType = Type.GetType(stored.EventType);
        if (clrType is null) return null;
        return (DomainEvent?)JsonSerializer.Deserialize(stored.EventData, clrType);
    }

    private (string type, Guid id) ParseStreamName(string streamName)
    {
        var dashIdx = streamName.IndexOf('-');
        var type = streamName[..dashIdx];
        var id = Guid.Parse(streamName[(dashIdx + 1)..]);
        return (type, id);
    }
}
