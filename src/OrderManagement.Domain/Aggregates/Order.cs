using OrderManagement.Domain.Abstractions;
using OrderManagement.Domain.Events;

namespace OrderManagement.Domain.Aggregates;

public enum OrderStatus { Pending, Confirmed, Processing, Shipped, Delivered, Cancelled }

public record OrderItem(Guid ProductId, string ProductName, int Quantity, decimal UnitPrice);

public class Order : AggregateRoot
{
    public Guid CustomerId { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;
    public string CustomerEmail { get; private set; } = string.Empty;
    public string ShippingAddress { get; private set; } = string.Empty;
    public List<OrderItem> Items { get; private set; } = new();
    public decimal Subtotal { get; private set; }
    public decimal Total => Subtotal;
    public OrderStatus Status { get; private set; }
    public string? TrackingCode { get; private set; }

    private Order() { }

    public static Order Create(
        Guid customerId, string customerName, string customerEmail, string shippingAddress)
    {
        if (string.IsNullOrWhiteSpace(shippingAddress))
            throw new DomainException("Endereço de entrega é obrigatório.");
        if (string.IsNullOrWhiteSpace(customerName))
            throw new DomainException("Nome do cliente é obrigatório.");

        var order = new Order();
        order.RaiseEvent(new OrderCreatedEvent(
            Guid.NewGuid(), customerId, customerName, customerEmail,
            shippingAddress, DateTime.UtcNow));
        return order;
    }

    public void AddItem(Guid productId, string productName, int quantity, decimal unitPrice)
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Itens só podem ser adicionados a pedidos pendentes.");
        if (quantity <= 0) throw new DomainException("Quantidade deve ser maior que zero.");
        if (unitPrice <= 0) throw new DomainException("Preço deve ser positivo.");

        RaiseEvent(new ItemAddedToOrderEvent(Id, productId, productName, quantity, unitPrice, DateTime.UtcNow));
    }

    public void Confirm()
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Apenas pedidos pendentes podem ser confirmados.");
        if (!Items.Any())
            throw new DomainException("Não é possível confirmar pedido sem itens.");

        RaiseEvent(new OrderConfirmedEvent(Id, Total, DateTime.UtcNow));
    }

    public void ProcessPayment(string paymentReference)
    {
        if (Status != OrderStatus.Confirmed)
            throw new DomainException("Pagamento só pode ser processado em pedidos confirmados.");
        if (string.IsNullOrWhiteSpace(paymentReference))
            throw new DomainException("Referência de pagamento é obrigatória.");

        RaiseEvent(new PaymentProcessedEvent(Id, paymentReference, Total, DateTime.UtcNow));
    }

    public void Ship(string trackingCode)
    {
        if (Status != OrderStatus.Processing)
            throw new DomainException("Apenas pedidos em processamento podem ser enviados.");
        if (string.IsNullOrWhiteSpace(trackingCode))
            throw new DomainException("Código de rastreamento é obrigatório.");

        RaiseEvent(new OrderShippedEvent(Id, trackingCode, DateTime.UtcNow));
    }

    public void Cancel(string reason)
    {
        if (Status is OrderStatus.Shipped or OrderStatus.Delivered)
            throw new DomainException("Pedido enviado ou entregue não pode ser cancelado.");
        if (Status == OrderStatus.Cancelled) return; // Idempotente

        RaiseEvent(new OrderCancelledEvent(Id, reason, DateTime.UtcNow));
    }

    protected override void ApplyEvent(DomainEvent evt)
    {
        switch (evt)
        {
            case OrderCreatedEvent e:
                Id = e.OrderId;
                CustomerId = e.CustomerId;
                CustomerName = e.CustomerName;
                CustomerEmail = e.CustomerEmail;
                ShippingAddress = e.ShippingAddress;
                Status = OrderStatus.Pending;
                break;
            case ItemAddedToOrderEvent e:
                Items.Add(new OrderItem(e.ProductId, e.ProductName, e.Quantity, e.UnitPrice));
                Subtotal += e.Quantity * e.UnitPrice;
                break;
            case OrderConfirmedEvent:
                Status = OrderStatus.Confirmed;
                break;
            case PaymentProcessedEvent:
                Status = OrderStatus.Processing;
                break;
            case OrderShippedEvent e:
                Status = OrderStatus.Shipped;
                TrackingCode = e.TrackingCode;
                break;
            case OrderCancelledEvent:
                Status = OrderStatus.Cancelled;
                break;
        }
    }
}
