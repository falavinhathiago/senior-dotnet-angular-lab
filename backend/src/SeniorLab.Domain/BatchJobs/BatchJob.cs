using SeniorLab.Domain.Abstractions;

namespace SeniorLab.Domain.BatchJobs;

public enum BatchStrategy
{
    ChannelPipeline = 0,
    ParallelForEachAsync = 1,
    SequentialBaseline = 2
}

public enum BatchJobStatus
{
    Queued = 0,
    Running = 1,
    Completed = 2,
    Failed = 3
}

public sealed class BatchJob : AggregateRoot
{
    private BatchJob(
        Guid id,
        string name,
        int totalItems,
        int maxDegreeOfParallelism,
        BatchStrategy strategy,
        int simulatedWorkMicroseconds)
        : base(id)
    {
        Name = name;
        TotalItems = totalItems;
        MaxDegreeOfParallelism = maxDegreeOfParallelism;
        Strategy = strategy;
        SimulatedWorkMicroseconds = simulatedWorkMicroseconds;
        Status = BatchJobStatus.Queued;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public string Name { get; }
    public int TotalItems { get; }
    public int MaxDegreeOfParallelism { get; }
    public BatchStrategy Strategy { get; }
    public int SimulatedWorkMicroseconds { get; }
    public BatchJobStatus Status { get; private set; }
    public int ProcessedItems { get; private set; }
    public int FailedItems { get; private set; }
    public double ElapsedMilliseconds { get; private set; }
    public double ItemsPerSecond { get; private set; }
    public int PeakWorkerThreads { get; private set; }
    public string? TraceId { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime? CompletedAtUtc { get; private set; }

    public static Result<BatchJob> Create(
        string name,
        int totalItems,
        int maxDegreeOfParallelism,
        BatchStrategy strategy,
        int simulatedWorkMicroseconds = 150)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<BatchJob>(Error.Validation("BatchJob.EmptyName", "Nome do job é obrigatório."));
        if (totalItems is < 100 or > 100_000)
            return Result.Failure<BatchJob>(Error.Validation("BatchJob.InvalidItemCount", "Quantidade de itens deve estar entre 100 e 100.000."));
        if (maxDegreeOfParallelism is < 1 or > 64)
            return Result.Failure<BatchJob>(Error.Validation("BatchJob.InvalidConcurrency", "Grau de paralelismo deve estar entre 1 e 64."));
        if (simulatedWorkMicroseconds is < 0 or > 5_000)
            return Result.Failure<BatchJob>(Error.Validation("BatchJob.InvalidWorkload", "Carga simulada deve estar entre 0 e 5000 µs."));

        var effectiveParallelism = strategy == BatchStrategy.SequentialBaseline ? 1 : maxDegreeOfParallelism;

        return Result.Success(new BatchJob(
            Guid.NewGuid(),
            name.Trim(),
            totalItems,
            effectiveParallelism,
            strategy,
            simulatedWorkMicroseconds));
    }

    public void MarkRunning(string? traceId)
    {
        Status = BatchJobStatus.Running;
        TraceId = traceId;
    }

    public void UpdateProgress(int processed, int failed)
    {
        ProcessedItems = processed;
        FailedItems = failed;
    }

    public void MarkCompleted(int processed, int failed, double elapsedMs, int peakWorkers)
    {
        ProcessedItems = processed;
        FailedItems = failed;
        ElapsedMilliseconds = Math.Round(elapsedMs, 2);
        ItemsPerSecond = elapsedMs > 0 ? Math.Round(processed / (elapsedMs / 1000.0), 1) : processed;
        PeakWorkerThreads = peakWorkers;
        Status = BatchJobStatus.Completed;
        CompletedAtUtc = DateTime.UtcNow;
    }

    public void MarkFailed()
    {
        Status = BatchJobStatus.Failed;
        CompletedAtUtc = DateTime.UtcNow;
    }
}
