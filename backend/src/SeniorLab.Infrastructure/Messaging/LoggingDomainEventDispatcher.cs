using Microsoft.Extensions.Logging;
using SeniorLab.Application.Abstractions;
using SeniorLab.Domain.Abstractions;
using SeniorLab.Infrastructure.Observability;

namespace SeniorLab.Infrastructure.Messaging;

public sealed class LoggingDomainEventDispatcher(ILogger<LoggingDomainEventDispatcher> logger)
    : IDomainEventDispatcher
{
    public Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in domainEvents)
        {
            using var activity = TelemetryConstants.ActivitySource.StartActivity($"DomainEvent.{domainEvent.GetType().Name}");
            activity?.SetTag("event.id", domainEvent.EventId.ToString());
            logger.LogInformation(
                "Dispatched domain event {EventType} ({EventId}) at {OccurredOnUtc}",
                domainEvent.GetType().Name,
                domainEvent.EventId,
                domainEvent.OccurredOnUtc);
        }

        return Task.CompletedTask;
    }
}
