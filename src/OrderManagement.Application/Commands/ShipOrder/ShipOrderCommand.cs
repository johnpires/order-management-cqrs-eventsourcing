using MediatR;

namespace OrderManagement.Application.Commands.ShipOrder;

public record ShipOrderCommand(Guid OrderId, string TrackingCode) : IRequest<Unit>;

public class ShipOrderCommandHandler : IRequestHandler<ShipOrderCommand, Unit>
{
    private readonly IOrderRepository _repo;
    public ShipOrderCommandHandler(IOrderRepository repo) => _repo = repo;

    public async Task<Unit> Handle(ShipOrderCommand cmd, CancellationToken ct)
    {
        var order = await _repo.GetByIdAsync(cmd.OrderId, ct)
            ?? throw new KeyNotFoundException($"Order {cmd.OrderId} não encontrado.");

        order.Ship(cmd.TrackingCode);
        await _repo.SaveAsync(order, ct);
        return Unit.Value;
    }
}
