using SeniorLab.Application.Abstractions;
using SeniorLab.Domain.Abstractions;
using SeniorLab.Domain.Orders;

namespace SeniorLab.Application.Orders;

public sealed record OrderItemInput(string Sku, string ProductName, int Quantity, decimal UnitPrice);

public sealed record CreateOrderCommand(
    string CustomerName,
    string Currency,
    IReadOnlyList<OrderItemInput> Items) : ICommand<OrderDto>;

public sealed record CompleteOrderCommand(Guid OrderId) : ICommand<OrderDto>;

public sealed record GetOrdersQuery : IQuery<IReadOnlyList<OrderDto>>;

public sealed record OrderItemDto(string Sku, string ProductName, int Quantity, decimal UnitPrice, decimal Subtotal);

public sealed record OrderDto(
    Guid Id,
    string CustomerName,
    string Currency,
    string Status,
    decimal TotalAmount,
    DateTime CreatedAtUtc,
    IReadOnlyList<OrderItemDto> Items)
{
    public static OrderDto FromDomain(Order order) => new(
        order.Id,
        order.CustomerName,
        order.Currency,
        order.Status.ToString(),
        order.Total.Amount,
        order.CreatedAtUtc,
        order.Items.Select(i => new OrderItemDto(
            i.Sku.Value,
            i.ProductName,
            i.Quantity,
            i.UnitPrice.Amount,
            i.Subtotal.Amount)).ToList());
}

public sealed class CreateOrderHandler(
    IOrderRepository repository,
    IDomainEventDispatcher eventDispatcher,
    IObservabilitySnapshotService observability)
    : ICommandHandler<CreateOrderCommand, OrderDto>
{
    public async Task<Result<OrderDto>> HandleAsync(CreateOrderCommand command, CancellationToken cancellationToken = default)
    {
        var domainItems = new List<(Sku, string, int, Money)>();

        foreach (var item in command.Items ?? [])
        {
            var skuResult = Sku.Create(item.Sku);
            if (skuResult.IsFailure)
                return Result.Failure<OrderDto>(skuResult.Error);

            var priceResult = Money.Create(item.UnitPrice, command.Currency);
            if (priceResult.IsFailure)
                return Result.Failure<OrderDto>(priceResult.Error);

            domainItems.Add((skuResult.Value, item.ProductName, item.Quantity, priceResult.Value));
        }

        var orderResult = Order.Create(command.CustomerName, command.Currency, domainItems);
        if (orderResult.IsFailure)
            return Result.Failure<OrderDto>(orderResult.Error);

        var order = orderResult.Value;
        await repository.AddAsync(order, cancellationToken);
        await eventDispatcher.DispatchAsync(order.DomainEvents, cancellationToken);
        order.ClearDomainEvents();
        observability.RecordOrderCreated();

        return Result.Success(OrderDto.FromDomain(order));
    }
}

public sealed class CompleteOrderHandler(
    IOrderRepository repository,
    IDomainEventDispatcher eventDispatcher)
    : ICommandHandler<CompleteOrderCommand, OrderDto>
{
    public async Task<Result<OrderDto>> HandleAsync(CompleteOrderCommand command, CancellationToken cancellationToken = default)
    {
        var order = await repository.GetByIdAsync(command.OrderId, cancellationToken);
        if (order is null)
            return Result.Failure<OrderDto>(Error.NotFound("Order.NotFound", "Pedido não encontrado."));

        var result = order.MarkAsCompleted();
        if (result.IsFailure)
            return Result.Failure<OrderDto>(result.Error);

        await eventDispatcher.DispatchAsync(order.DomainEvents, cancellationToken);
        order.ClearDomainEvents();

        return Result.Success(OrderDto.FromDomain(order));
    }
}

public sealed class GetOrdersHandler(IOrderRepository repository)
    : IQueryHandler<GetOrdersQuery, IReadOnlyList<OrderDto>>
{
    public async Task<IReadOnlyList<OrderDto>> HandleAsync(GetOrdersQuery query, CancellationToken cancellationToken = default)
    {
        var orders = await repository.ListAsync(cancellationToken);
        return orders
            .OrderByDescending(o => o.CreatedAtUtc)
            .Select(OrderDto.FromDomain)
            .ToList();
    }
}
