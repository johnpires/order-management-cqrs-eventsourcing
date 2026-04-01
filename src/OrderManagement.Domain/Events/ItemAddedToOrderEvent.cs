using OrderManagement.Domain.Abstractions;

namespace OrderManagement.Domain.Events;

public record ItemAddedToOrderEvent(
    Guid OrderId,
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    DateTime OccurredAt
) : DomainEvent;
