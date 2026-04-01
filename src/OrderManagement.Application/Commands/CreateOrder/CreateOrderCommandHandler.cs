using MediatR;
using OrderManagement.Domain.Aggregates;
using OrderManagement.Domain.Interfaces;

namespace OrderManagement.Application.Commands.CreateOrder;

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, CreateOrderResult>
{
    private readonly IOrderRepository _repo;

    public CreateOrderCommandHandler(IOrderRepository repo) => _repo = repo;

    public async Task<CreateOrderResult> Handle(CreateOrderCommand cmd, CancellationToken ct)
    {
        var order = Order.Create(cmd.CustomerId, cmd.CustomerName, cmd.CustomerEmail, cmd.ShippingAddress);

        foreach (var item in cmd.Items)
            order.AddItem(item.ProductId, item.ProductName, item.Quantity, item.UnitPrice);

        order.Confirm();
        await _repo.SaveAsync(order, ct);

        return new CreateOrderResult(order.Id, order.Total);
    }
}
