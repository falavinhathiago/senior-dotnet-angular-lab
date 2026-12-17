using SeniorLab.Domain.Abstractions;

namespace SeniorLab.Domain.Orders;

public sealed record OrderCreatedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid OrderId,
    string CustomerName,
    decimal TotalAmount,
    string Currency) : IDomainEvent;

public sealed record OrderCompletedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid OrderId) : IDomainEvent;
