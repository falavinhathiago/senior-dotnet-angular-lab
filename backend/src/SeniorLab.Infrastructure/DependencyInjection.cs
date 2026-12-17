using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using SeniorLab.Application.Abstractions;
using SeniorLab.Domain.BatchJobs;
using SeniorLab.Domain.Orders;
using SeniorLab.Domain.Study;
using SeniorLab.Infrastructure.Messaging;
using SeniorLab.Infrastructure.Observability;
using SeniorLab.Infrastructure.Parallelism;
using SeniorLab.Infrastructure.Persistence;

namespace SeniorLab.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
        services.AddSingleton<IBatchJobRepository, InMemoryBatchJobRepository>();
        services.AddSingleton<IStudyTopicRepository, InMemoryStudyTopicRepository>();
        services.AddScoped<IDomainEventDispatcher, LoggingDomainEventDispatcher>();

        services.AddSingleton<IBatchProcessor, ChannelBatchProcessor>();
        services.AddSingleton<IBatchProcessor, ParallelForEachBatchProcessor>();
        services.AddSingleton<IBatchProcessor, SequentialBatchProcessor>();
        services.AddSingleton<IBatchProcessorFactory, BatchProcessorFactory>();
        services.AddSingleton<IBatchJobQueue, ChannelBatchJobQueue>();
        services.AddHostedService<BatchBackgroundWorker>();

        var observabilityStore = new InMemoryObservabilityStore();
        services.AddSingleton(observabilityStore);
        services.AddSingleton<IObservabilitySnapshotService>(observabilityStore);

        var otlpEndpoint = configuration["OpenTelemetry:OtlpEndpoint"];

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(
                    serviceName: TelemetryConstants.ServiceName,
                    serviceVersion: TelemetryConstants.ServiceVersion))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(TelemetryConstants.ServiceName)
                    .AddAspNetCoreInstrumentation(opts =>
                    {
                        opts.RecordException = true;
                        opts.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/health");
                    })
                    .AddHttpClientInstrumentation()
                    .AddProcessor(new SimpleActivityExportProcessor(new LiveTraceExporter(observabilityStore)));

                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                {
                    tracing.AddOtlpExporter(opts => opts.Endpoint = new Uri(otlpEndpoint));
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(TelemetryConstants.ServiceName)
                    .AddAspNetCoreInstrumentation()
                    .AddRuntimeInstrumentation();

                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                {
                    metrics.AddOtlpExporter(opts => opts.Endpoint = new Uri(otlpEndpoint));
                }
            });

        return services;
    }
}
