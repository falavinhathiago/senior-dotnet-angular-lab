using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace SeniorLab.Infrastructure.Observability;

public static class TelemetryConstants
{
    public const string ServiceName = "SeniorLab.Api";
    public const string ServiceVersion = "1.0.0";

    public static readonly ActivitySource ActivitySource = new(ServiceName, ServiceVersion);
    public static readonly Meter Meter = new(ServiceName, ServiceVersion);

    public static readonly Counter<long> OrdersCreatedCounter =
        Meter.CreateCounter<long>("seniorlab.orders.created", unit: "{orders}", description: "Total orders created");

    public static readonly Counter<long> BatchItemsProcessedCounter =
        Meter.CreateCounter<long>("seniorlab.batch.items.processed", unit: "{items}", description: "Total batch items processed");

    public static readonly Histogram<double> BatchThroughputHistogram =
        Meter.CreateHistogram<double>("seniorlab.batch.throughput", unit: "items/s", description: "Batch processing throughput");
}
