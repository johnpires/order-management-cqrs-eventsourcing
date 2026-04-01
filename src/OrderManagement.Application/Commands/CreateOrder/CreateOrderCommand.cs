using MediatR;

namespace OrderManagement.Application.Commands.CreateOrder;

public record CreateOrderCommand(
    Guid CustomerId,
    string CustomerName,
    string CustomerEmail,
    string ShippingAddress,
    List<OrderItemRequest> Items
) : IRequest<CreateOrderResult>;

public record OrderItemRequest(Guid ProductId, string ProductName, int Quantity, decimal UnitPrice);
public record CreateOrderResult(Guid OrderId, decimal Total);
