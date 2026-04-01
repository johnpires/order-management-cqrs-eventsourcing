using OrderManagement.Domain.Abstractions;

namespace OrderManagement.Domain.Events;

public record OrderShippedEvent(
    Guid OrderId,
    string TrackingCode,
    DateTime ShippedAt
) : DomainEvent;
