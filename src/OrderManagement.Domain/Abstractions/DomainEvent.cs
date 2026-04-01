namespace OrderManagement.Domain.Abstractions;

public abstract record DomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    public int SchemaVersion { get; init; } = 1;
}
