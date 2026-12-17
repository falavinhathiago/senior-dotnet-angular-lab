using SeniorLab.Domain.Abstractions;

namespace SeniorLab.Domain.Orders;

public enum OrderStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Cancelled = 3
}

public sealed class OrderItem : Entity
{
    internal OrderItem(Guid id, Sku sku, string productName, int quantity, Money unitPrice)
        : base(id)
    {
        Sku = sku;
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public Sku Sku { get; }
    public string ProductName { get; }
    public int Quantity { get; }
    public Money UnitPrice { get; }
    public Money Subtotal => UnitPrice.Multiply(Quantity);
}

public sealed class Order : AggregateRoot
{
    private readonly List<OrderItem> _items = [];

    private Order(Guid id, string customerName, string currency, DateTime createdAtUtc)
        : base(id)
    {
        CustomerName = customerName;
        Currency = currency;
        Status = OrderStatus.Pending;
        CreatedAtUtc = createdAtUtc;
    }

    public string CustomerName { get; }
    public string Currency { get; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public Money Total => _items.Aggregate(
        Money.Zero(Currency),
        (acc, item) => acc.Add(item.Subtotal));

    public static Result<Order> Create(
        string customerName,
        string currency,
        IEnumerable<(Sku Sku, string ProductName, int Quantity, Money UnitPrice)> items)
    {
        if (string.IsNullOrWhiteSpace(customerName) || customerName.Trim().Length < 3)
            return Result.Failure<Order>(Error.Validation("Order.InvalidCustomer", "Nome do cliente deve ter pelo menos 3 caracteres."));

        var itemList = items.ToList();
        if (itemList.Count == 0)
            return Result.Failure<Order>(Error.Validation("Order.EmptyItems", "Um pedido precisa conter ao menos um item."));

        var normalizedCurrency = currency.Trim().ToUpperInvariant();
        var order = new Order(Guid.NewGuid(), customerName.Trim(), normalizedCurrency, DateTime.UtcNow);

        foreach (var (sku, productName, quantity, unitPrice) in itemList)
        {
            if (string.IsNullOrWhiteSpace(productName))
                return Result.Failure<Order>(Error.Validation("OrderItem.EmptyName", "Nome do produto é obrigatório."));
            if (quantity <= 0)
                return Result.Failure<Order>(Error.Validation("OrderItem.InvalidQuantity", "Quantidade deve ser maior que zero."));
            if (unitPrice.Currency != normalizedCurrency)
                return Result.Failure<Order>(Error.Validation("OrderItem.CurrencyMismatch", "Todos os itens devem usar a mesma moeda do pedido."));

            order._items.Add(new OrderItem(Guid.NewGuid(), sku, productName.Trim(), quantity, unitPrice));
        }

        order.RaiseDomainEvent(new OrderCreatedDomainEvent(
            Guid.NewGuid(),
            DateTime.UtcNow,
            order.Id,
            order.CustomerName,
            order.Total.Amount,
            order.Currency));

        return Result.Success(order);
    }

    public Result MarkAsCompleted()
    {
        if (Status == OrderStatus.Cancelled)
            return Result.Failure(Error.Conflict("Order.AlreadyCancelled", "Não é possível concluir um pedido cancelado."));

        if (Status == OrderStatus.Completed)
            return Result.Success();

        Status = OrderStatus.Completed;
        RaiseDomainEvent(new OrderCompletedDomainEvent(Guid.NewGuid(), DateTime.UtcNow, Id));
        return Result.Success();
    }
}
