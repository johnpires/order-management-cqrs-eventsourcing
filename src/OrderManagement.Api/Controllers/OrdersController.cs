using MediatR;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Commands.CancelOrder;
using OrderManagement.Application.Commands.CreateOrder;
using OrderManagement.Application.Commands.ShipOrder;
using OrderManagement.Application.Queries.GetOrderById;
using OrderManagement.Application.Queries.ListOrders;

namespace OrderManagement.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly ISender _sender;
    public OrdersController(ISender sender) => _sender = sender;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest request)
    {
        var command = new CreateOrderCommand(
            request.CustomerId, request.CustomerName, request.CustomerEmail,
            request.ShippingAddress,
            request.Items.Select(i => new OrderItemRequest(
                i.ProductId, i.ProductName, i.Quantity, i.UnitPrice)).ToList());

        var result = await _sender.Send(command, HttpContext.RequestAborted);
        return CreatedAtAction(nameof(GetById), new { id = result.OrderId }, result);
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ListOrdersQuery query)
    {
        var result = await _sender.Send(query, HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _sender.Send(new GetOrderByIdQuery(id), HttpContext.RequestAborted);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("{id:guid}/ship")]
    public async Task<IActionResult> Ship(Guid id, [FromBody] ShipOrderRequest request)
    {
        await _sender.Send(new ShipOrderCommand(id, request.TrackingCode), HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelOrderRequest request)
    {
        await _sender.Send(new CancelOrderCommand(id, request.Reason), HttpContext.RequestAborted);
        return NoContent();
    }
}

public record CreateOrderRequest(
    Guid CustomerId, string CustomerName, string CustomerEmail,
    string ShippingAddress, List<CreateOrderItemRequest> Items);
public record CreateOrderItemRequest(Guid ProductId, string ProductName, int Quantity, decimal UnitPrice);
public record ShipOrderRequest(string TrackingCode);
public record CancelOrderRequest(string Reason);
