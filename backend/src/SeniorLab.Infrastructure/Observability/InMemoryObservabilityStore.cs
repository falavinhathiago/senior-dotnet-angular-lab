using System.Collections.Concurrent;
using System.Diagnostics;
using OpenTelemetry;
using SeniorLab.Application.Abstractions;

namespace SeniorLab.Infrastructure.Observability;

public sealed class InMemoryObservabilityStore : IObservabilitySnapshotService
{
    private const int MaxTraces = 40;
    private readonly ConcurrentQueue<TraceSpanDto> _traces = new();
    private readonly DateTime _startedAtUtc = DateTime.UtcNow;

    private long _totalOrdersCreated;
    private long _totalBatchItemsProcessed;
    private long _totalBatchJobsExecuted;
    private double _sumThroughput;
    private readonly object _throughputLock = new();

    public void RecordActivity(Activity activity)
    {
        var tags = activity.Tags
            .Take(8)
            .ToDictionary(kv => kv.Key, kv => kv.Value ?? string.Empty);

        var span = new TraceSpanDto(
            activity.TraceId.ToString(),
            activity.SpanId.ToString(),
            activity.DisplayName,
            activity.Source.Name,
            Math.Round(activity.Duration.TotalMilliseconds, 2),
            activity.Status == ActivityStatusCode.Error ? "Error" : "Ok",
            activity.StartTimeUtc,
            tags);

        _traces.Enqueue(span);
        while (_traces.Count > MaxTraces && _traces.TryDequeue(out _))
        {
        }
    }

    public void RecordOrderCreated()
    {
        Interlocked.Increment(ref _totalOrdersCreated);
        TelemetryConstants.OrdersCreatedCounter.Add(1);
    }

    public void RecordBatchCompleted(int itemsProcessed, double itemsPerSecond)
    {
        Interlocked.Add(ref _totalBatchItemsProcessed, itemsProcessed);
        Interlocked.Increment(ref _totalBatchJobsExecuted);
        lock (_throughputLock)
        {
            _sumThroughput += itemsPerSecond;
        }

        TelemetryConstants.BatchItemsProcessedCounter.Add(itemsProcessed);
        TelemetryConstants.BatchThroughputHistogram.Record(itemsPerSecond);
    }

    public ObservabilitySnapshotDto GetSnapshot()
    {
        using var process = Process.GetCurrentProcess();
        var jobsExecuted = Interlocked.Read(ref _totalBatchJobsExecuted);
        double avgThroughput;
        lock (_throughputLock)
        {
            avgThroughput = jobsExecuted > 0 ? Math.Round(_sumThroughput / jobsExecuted, 1) : 0;
        }

        var metrics = new RuntimeMetricsDto(
            ManagedMemoryMb: Math.Round(GC.GetTotalMemory(false) / (1024.0 * 1024.0), 2),
            WorkingSetMb: Math.Round(process.WorkingSet64 / (1024.0 * 1024.0), 2),
            ThreadPoolThreads: ThreadPool.ThreadCount,
            ProcessorCount: Environment.ProcessorCount,
            TotalOrdersCreated: Interlocked.Read(ref _totalOrdersCreated),
            TotalBatchItemsProcessed: Interlocked.Read(ref _totalBatchItemsProcessed),
            TotalBatchJobsExecuted: jobsExecuted,
            AverageBatchThroughputItemsPerSec: avgThroughput,
            Uptime: DateTime.UtcNow - _startedAtUtc);

        var recentTraces = _traces.Reverse().Take(25).ToList();

        return new ObservabilitySnapshotDto(
            TelemetryConstants.ServiceName,
            Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
            "Healthy",
            metrics,
            recentTraces);
    }
}

public sealed class LiveTraceExporter(InMemoryObservabilityStore store) : BaseExporter<Activity>
{
    public override ExportResult Export(in Batch<Activity> batch)
    {
        foreach (var activity in batch)
        {
            store.RecordActivity(activity);
        }

        return ExportResult.Success;
    }
}
