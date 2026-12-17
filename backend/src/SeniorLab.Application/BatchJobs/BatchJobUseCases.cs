using SeniorLab.Application.Abstractions;
using SeniorLab.Domain.Abstractions;
using SeniorLab.Domain.BatchJobs;

namespace SeniorLab.Application.BatchJobs;

public sealed record StartBatchJobCommand(
    string Name,
    int TotalItems,
    int MaxDegreeOfParallelism,
    BatchStrategy Strategy,
    int SimulatedWorkMicroseconds = 150) : ICommand<BatchJobDto>;

public sealed record GetBatchJobsQuery : IQuery<IReadOnlyList<BatchJobDto>>;

public sealed record BatchJobDto(
    Guid Id,
    string Name,
    int TotalItems,
    int MaxDegreeOfParallelism,
    string Strategy,
    int SimulatedWorkMicroseconds,
    string Status,
    int ProcessedItems,
    int FailedItems,
    double ProgressPercentage,
    double ElapsedMilliseconds,
    double ItemsPerSecond,
    int PeakWorkerThreads,
    string? TraceId,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc)
{
    public static BatchJobDto FromDomain(BatchJob job) => new(
        job.Id,
        job.Name,
        job.TotalItems,
        job.MaxDegreeOfParallelism,
        job.Strategy.ToString(),
        job.SimulatedWorkMicroseconds,
        job.Status.ToString(),
        job.ProcessedItems,
        job.FailedItems,
        job.TotalItems > 0 ? Math.Round(job.ProcessedItems * 100.0 / job.TotalItems, 1) : 0,
        job.ElapsedMilliseconds,
        job.ItemsPerSecond,
        job.PeakWorkerThreads,
        job.TraceId,
        job.CreatedAtUtc,
        job.CompletedAtUtc);
}

public sealed class StartBatchJobHandler(
    IBatchJobRepository repository,
    IBatchJobQueue queue)
    : ICommandHandler<StartBatchJobCommand, BatchJobDto>
{
    public async Task<Result<BatchJobDto>> HandleAsync(StartBatchJobCommand command, CancellationToken cancellationToken = default)
    {
        var jobResult = BatchJob.Create(
            command.Name,
            command.TotalItems,
            command.MaxDegreeOfParallelism,
            command.Strategy,
            command.SimulatedWorkMicroseconds);

        if (jobResult.IsFailure)
            return Result.Failure<BatchJobDto>(jobResult.Error);

        var job = jobResult.Value;
        await repository.AddAsync(job, cancellationToken);
        await queue.EnqueueAsync(job.Id, cancellationToken);

        return Result.Success(BatchJobDto.FromDomain(job));
    }
}

public sealed class GetBatchJobsHandler(IBatchJobRepository repository)
    : IQueryHandler<GetBatchJobsQuery, IReadOnlyList<BatchJobDto>>
{
    public async Task<IReadOnlyList<BatchJobDto>> HandleAsync(GetBatchJobsQuery query, CancellationToken cancellationToken = default)
    {
        var jobs = await repository.ListAsync(cancellationToken);
        return jobs
            .OrderByDescending(j => j.CreatedAtUtc)
            .Select(BatchJobDto.FromDomain)
            .ToList();
    }
}
