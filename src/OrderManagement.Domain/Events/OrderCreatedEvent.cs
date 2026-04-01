using OrderManagement.Domain.Abstractions;

namespace OrderManagement.Domain.Events;

public record OrderCreatedEvent(
    Guid OrderId,
    Guid CustomerId,
    string CustomerName,
    string CustomerEmail,
    string ShippingAddress,
    DateTime OccurredAt
) : DomainEvent;
