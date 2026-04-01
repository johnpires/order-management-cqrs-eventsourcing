namespace OrderManagement.Infrastructure.Persistence.Models;

public class StoredEvent
{
    public Guid Id { get; set; }
    public Guid StreamId { get; set; }
    public string StreamType { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string EventData { get; set; } = string.Empty;
    public string? Metadata { get; set; }
    public long Version { get; set; }
    public DateTime OccurredAt { get; set; }
}
