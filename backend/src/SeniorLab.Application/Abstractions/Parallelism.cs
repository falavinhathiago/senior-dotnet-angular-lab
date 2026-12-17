using SeniorLab.Domain.BatchJobs;

namespace SeniorLab.Application.Abstractions;

public sealed record BatchExecutionReport(
    int ProcessedItems,
    int FailedItems,
    double ElapsedMilliseconds,
    int PeakWorkerThreads);

public interface IBatchProcessor
{
    BatchStrategy Strategy { get; }
    Task<BatchExecutionReport> ExecuteAsync(
        BatchJob job,
        Action<int, int> onProgress,
        CancellationToken cancellationToken);
}

public interface IBatchProcessorFactory
{
    IBatchProcessor Resolve(BatchStrategy strategy);
}

public interface IBatchJobQueue
{
    ValueTask EnqueueAsync(Guid jobId, CancellationToken cancellationToken = default);
    IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken);
}
