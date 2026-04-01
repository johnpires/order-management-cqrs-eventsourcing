namespace OrderManagement.Domain.Abstractions;

public abstract class AggregateRoot
{
    private readonly List<DomainEvent> _uncommittedEvents = new();

    public Guid Id { get; protected set; }
    public long Version { get; private set; } = -1;
    public IReadOnlyList<DomainEvent> UncommittedEvents => _uncommittedEvents.AsReadOnly();

    protected void RaiseEvent(DomainEvent evt)
    {
        ApplyEvent(evt);
        _uncommittedEvents.Add(evt);
    }

    public void LoadFromHistory(IEnumerable<DomainEvent> events)
    {
        foreach (var evt in events)
        {
            ApplyEvent(evt);
            Version++;
        }
    }

    public void MarkChangesAsCommitted() => _uncommittedEvents.Clear();

    protected abstract void ApplyEvent(DomainEvent evt);
}
