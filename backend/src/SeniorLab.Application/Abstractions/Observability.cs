namespace SeniorLab.Application.Abstractions;

public sealed record TraceSpanDto(
    string TraceId,
    string SpanId,
    string OperationName,
    string SourceName,
    double DurationMs,
    string Status,
    DateTime StartTimeUtc,
    IReadOnlyDictionary<string, string> Tags);

public sealed record RuntimeMetricsDto(
    double ManagedMemoryMb,
    double WorkingSetMb,
    int ThreadPoolThreads,
    int ProcessorCount,
    long TotalOrdersCreated,
    long TotalBatchItemsProcessed,
    long TotalBatchJobsExecuted,
    double AverageBatchThroughputItemsPerSec,
    TimeSpan Uptime);

public sealed record ObservabilitySnapshotDto(
    string ServiceName,
    string Environment,
    string HealthStatus,
    RuntimeMetricsDto Metrics,
    IReadOnlyList<TraceSpanDto> RecentTraces);

public interface IObservabilitySnapshotService
{
    ObservabilitySnapshotDto GetSnapshot();
    void RecordOrderCreated();
    void RecordBatchCompleted(int itemsProcessed, double itemsPerSecond);
}
