using FluentAssertions;
using OrderManagement.Domain.Abstractions;
using OrderManagement.Domain.Aggregates;
using OrderManagement.Domain.Events;
using Xunit;

namespace OrderManagement.UnitTests.Domain;

public class OrderAggregateTests
{
    private static Order CreateBasicOrder() =>
        Order.Create(Guid.NewGuid(), "Cliente Teste", "cliente@email.com", "Rua das Flores, 123");

    [Fact]
    public void Create_ShouldRaiseOrderCreatedEvent()
    {
        var order = CreateBasicOrder();

        order.UncommittedEvents.Should().HaveCount(1);
        order.UncommittedEvents[0].Should().BeOfType<OrderCreatedEvent>();
        order.Status.Should().Be(OrderStatus.Pending);
        order.Items.Should().BeEmpty();
        order.Total.Should().Be(0);
    }

    [Fact]
    public void AddItem_ToNewOrder_ShouldUpdateTotals()
    {
        var order = CreateBasicOrder();
        var productId = Guid.NewGuid();

        order.AddItem(productId, "Produto A", 3, 50m);

        order.Items.Should().HaveCount(1);
        order.Total.Should().Be(150m);
        order.UncommittedEvents.Should().HaveCount(2);
    }

    [Fact]
    public void Confirm_WithItems_ShouldChangeStatus()
    {
        var order = CreateBasicOrder();
        order.AddItem(Guid.NewGuid(), "Produto A", 1, 100m);

        order.Confirm();

        order.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public void Confirm_WithoutItems_ShouldThrowDomainException()
    {
        var order = CreateBasicOrder();

        order.Invoking(o => o.Confirm())
            .Should().Throw<DomainException>()
            .WithMessage("*sem itens*");
    }

    [Fact]
    public void FullLifecycle_ShouldTransitionCorrectly()
    {
        var order = CreateBasicOrder();
        order.AddItem(Guid.NewGuid(), "Produto A", 2, 75m);
        order.Confirm();
        order.ProcessPayment("PAY-REF-001");
        order.Ship("TRACK-BR-12345");

        order.Status.Should().Be(OrderStatus.Shipped);
        order.Total.Should().Be(150m);
        order.TrackingCode.Should().Be("TRACK-BR-12345");
        order.UncommittedEvents.Should().HaveCount(5); // Created + ItemAdded + Confirmed + Payment + Shipped
    }

    [Fact]
    public void Cancel_AfterShipping_ShouldThrowDomainException()
    {
        var order = CreateBasicOrder();
        order.AddItem(Guid.NewGuid(), "Prod", 1, 100m);
        order.Confirm();
        order.ProcessPayment("PAY-123");
        order.Ship("TRACK-XYZ");

        order.Invoking(o => o.Cancel("Desistência"))
            .Should().Throw<DomainException>()
            .WithMessage("*enviado ou entregue*");
    }

    [Fact]
    public void Cancel_Twice_ShouldBeIdempotent()
    {
        var order = CreateBasicOrder();
        order.AddItem(Guid.NewGuid(), "Prod", 1, 100m);
        order.Cancel("Motivo 1");
        var eventsAfterFirstCancel = order.UncommittedEvents.Count;

        order.Cancel("Motivo 2");  // Segunda chamada — não deve gerar novo evento

        order.UncommittedEvents.Should().HaveCount(eventsAfterFirstCancel);
        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public void LoadFromHistory_ShouldReconstituteExactState()
    {
        var orderId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var history = new List<DomainEvent>
        {
            new OrderCreatedEvent(orderId, customerId, "Ana", "ana@email.com", "Rua B, 5", DateTime.UtcNow),
            new ItemAddedToOrderEvent(orderId, Guid.NewGuid(), "Produto X", 4, 25m, DateTime.UtcNow),
            new OrderConfirmedEvent(orderId, 100m, DateTime.UtcNow),
            new PaymentProcessedEvent(orderId, "PAY-999", 100m, DateTime.UtcNow),
            new OrderShippedEvent(orderId, "TRACK-AAA", DateTime.UtcNow)
        };

        var order = (Order)Activator.CreateInstance(typeof(Order), nonPublic: true)!;
        order.LoadFromHistory(history);

        order.Id.Should().Be(orderId);
        order.CustomerId.Should().Be(customerId);
        order.CustomerName.Should().Be("Ana");
        order.Total.Should().Be(100m);
        order.Status.Should().Be(OrderStatus.Shipped);
        order.TrackingCode.Should().Be("TRACK-AAA");
        order.Version.Should().Be(4);
        order.UncommittedEvents.Should().BeEmpty();
    }
}
