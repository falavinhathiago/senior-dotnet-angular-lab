using Microsoft.AspNetCore.Mvc;
using SeniorLab.Application.Abstractions;
using SeniorLab.Application.Orders;
using SeniorLab.Domain.Abstractions;

namespace SeniorLab.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
public sealed class OrdersController(
    IQueryHandler<GetOrdersQuery, IReadOnlyList<OrderDto>> getOrdersHandler,
    ICommandHandler<CreateOrderCommand, OrderDto> createOrderHandler,
    ICommandHandler<CompleteOrderCommand, OrderDto> completeOrderHandler) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> List(CancellationToken cancellationToken)
    {
        var orders = await getOrdersHandler.HandleAsync(new GetOrdersQuery(), cancellationToken);
        return Ok(orders);
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create(
        [FromBody] CreateOrderCommand command,
        CancellationToken cancellationToken)
    {
        var result = await createOrderHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(List), new { id = result.Value.Id }, result.Value)
            : ToProblem(result.Error);
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<ActionResult<OrderDto>> Complete(Guid id, CancellationToken cancellationToken)
    {
        var result = await completeOrderHandler.HandleAsync(new CompleteOrderCommand(id), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error);
    }

    private ActionResult ToProblem(Error error)
    {
        var status = error.Code.Contains("NotFound") ? StatusCodes.Status404NotFound
            : error.Code.Contains("Already") ? StatusCodes.Status409Conflict
            : StatusCodes.Status400BadRequest;

        return Problem(statusCode: status, title: error.Code, detail: error.Message);
    }
}
