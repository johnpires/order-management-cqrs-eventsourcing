using MediatR;

namespace OrderManagement.Application.Commands.CancelOrder;

public record CancelOrderCommand(Guid OrderId, string Reason) : IRequest<Unit>;

public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, Unit>
{
    private readonly IOrderRepository _repo;
    public CancelOrderCommandHandler(IOrderRepository repo) => _repo = repo;

    public async Task<Unit> Handle(CancelOrderCommand cmd, CancellationToken ct)
    {
        var order = await _repo.GetByIdAsync(cmd.OrderId, ct)
            ?? throw new KeyNotFoundException($"Order {cmd.OrderId} não encontrado.");

        order.Cancel(cmd.Reason);
        await _repo.SaveAsync(order, ct);
        return Unit.Value;
    }
}
