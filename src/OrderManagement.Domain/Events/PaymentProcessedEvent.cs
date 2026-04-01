using OrderManagement.Domain.Abstractions;

namespace OrderManagement.Domain.Events;

public record PaymentProcessedEvent(
    Guid OrderId,
    string PaymentReference,
    decimal Amount,
    DateTime OccurredAt
) : DomainEvent;
