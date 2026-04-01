using OrderManagement.Domain.Abstractions;

namespace OrderManagement.Domain.Events;

public record OrderConfirmedEvent(
    Guid OrderId,
    decimal Total,
    DateTime OccurredAt
) : DomainEvent;
