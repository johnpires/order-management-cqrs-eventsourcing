using OrderManagement.Domain.Abstractions;

namespace OrderManagement.Domain.Events;

public record OrderCancelledEvent(
    Guid OrderId,
    string Reason,
    DateTime OccurredAt
) : DomainEvent;
