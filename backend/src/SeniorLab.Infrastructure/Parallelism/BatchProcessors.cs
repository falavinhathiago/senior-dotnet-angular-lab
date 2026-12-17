using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SeniorLab.Application.Abstractions;
using SeniorLab.Domain.BatchJobs;
using SeniorLab.Infrastructure.Observability;

namespace SeniorLab.Infrastructure.Parallelism;

internal static class WorkloadSimulator
{
    public static bool ProcessItem(int index, int simulatedWorkMicroseconds)
    {
        var input = Encoding.UTF8.GetBytes($"order-event-{index}-payload-validation");
        var hash = SHA256.HashData(input);

        if (simulatedWorkMicroseconds > 0)
        {
            var ticksToSpin = (long)(simulatedWorkMicroseconds * (Stopwatch.Frequency / 1_000_000.0));
            var start = Stopwatch.GetTimestamp();
            var accumulator = hash[0];
            while (Stopwatch.GetTimestamp() - start < ticksToSpin)
            {
                accumulator = (byte)((accumulator * 31) ^ index);
            }
        }

        return hash[0] != 255 || index >= 0;
    }
}

public sealed class ChannelBatchProcessor : IBatchProcessor
{
    public BatchStrategy Strategy => BatchStrategy.ChannelPipeline;

    public async Task<BatchExecutionReport> ExecuteAsync(
        BatchJob job,
        Action<int, int> onProgress,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConstants.ActivitySource.StartActivity("Batch.ChannelPipeline");
        activity?.SetTag("batch.id", job.Id.ToString());
        activity?.SetTag("batch.items", job.TotalItems);
        activity?.SetTag("batch.workers", job.MaxDegreeOfParallelism);

        var stopwatch = Stopwatch.StartNew();
        var channel = Channel.CreateBounded<int>(new BoundedChannelOptions(Math.Max(job.MaxDegreeOfParallelism * 64, 256))
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleWriter = true,
            SingleReader = false
        });

        var processed = 0;
        var failed = 0;
        var activeThreads = new ConcurrentDictionary<int, byte>();
        var progressStep = Math.Max(job.TotalItems / 20, 1);

        var producer = Task.Run(async () =>
        {
            try
            {
                for (var i = 0; i < job.TotalItems; i++)
                {
                    await channel.Writer.WriteAsync(i, cancellationToken);
                }
            }
            finally
            {
                channel.Writer.Complete();
            }
        }, cancellationToken);

        var consumers = Enumerable.Range(0, job.MaxDegreeOfParallelism)
            .Select(_ => Task.Run(async () =>
            {
                await foreach (var item in channel.Reader.ReadAllAsync(cancellationToken))
                {
                    activeThreads.TryAdd(Environment.CurrentManagedThreadId, 0);
                    if (WorkloadSimulator.ProcessItem(item, job.SimulatedWorkMicroseconds))
                    {
                        var current = Interlocked.Increment(ref processed);
                        if (current % progressStep == 0)
                            onProgress(current, Volatile.Read(ref failed));
                    }
                    else
                    {
                        Interlocked.Increment(ref failed);
                    }
                }
            }, cancellationToken))
            .ToArray();

        await Task.WhenAll(consumers.Prepend(producer));
        stopwatch.Stop();

        activity?.SetTag("batch.elapsed_ms", Math.Round(stopwatch.Elapsed.TotalMilliseconds, 2));
        activity?.SetTag("batch.peak_threads", activeThreads.Count);

        return new BatchExecutionReport(processed, failed, stopwatch.Elapsed.TotalMilliseconds, activeThreads.Count);
    }
}

public sealed class ParallelForEachBatchProcessor : IBatchProcessor
{
    public BatchStrategy Strategy => BatchStrategy.ParallelForEachAsync;

    public async Task<BatchExecutionReport> ExecuteAsync(
        BatchJob job,
        Action<int, int> onProgress,
        CancellationToken cancellationToken)
    {
        using var activity = TelemetryConstants.ActivitySource.StartActivity("Batch.ParallelForEachAsync");
        activity?.SetTag("batch.id", job.Id.ToString());
        activity?.SetTag("batch.items", job.TotalItems);
        activity?.SetTag("batch.workers", job.MaxDegreeOfParallelism);

        var stopwatch = Stopwatch.StartNew();
        var processed = 0;
        var failed = 0;
        var activeThreads = new ConcurrentDictionary<int, byte>();
        var progressStep = Math.Max(job.TotalItems / 20, 1);

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = job.MaxDegreeOfParallelism,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(Enumerable.Range(0, job.TotalItems), options, (item, _) =>
        {
            activeThreads.TryAdd(Environment.CurrentManagedThreadId, 0);
            if (WorkloadSimulator.ProcessItem(item, job.SimulatedWorkMicroseconds))
            {
                var current = Interlocked.Increment(ref processed);
                if (current % progressStep == 0)
                    onProgress(current, Volatile.Read(ref failed));
            }
            else
            {
                Interlocked.Increment(ref failed);
            }

            return ValueTask.CompletedTask;
        });

        stopwatch.Stop();
        activity?.SetTag("batch.elapsed_ms", Math.Round(stopwatch.Elapsed.TotalMilliseconds, 2));
        activity?.SetTag("batch.peak_threads", activeThreads.Count);

        return new BatchExecutionReport(processed, failed, stopwatch.Elapsed.TotalMilliseconds, activeThreads.Count);
    }
}

public sealed class SequentialBatchProcessor : IBatchProcessor
{
    public BatchStrategy Strategy => BatchStrategy.SequentialBaseline;

    public Task<BatchExecutionReport> ExecuteAsync(
        BatchJob job,
        Action<int, int> onProgress,
        CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            using var activity = TelemetryConstants.ActivitySource.StartActivity("Batch.SequentialBaseline");
            activity?.SetTag("batch.id", job.Id.ToString());
            activity?.SetTag("batch.items", job.TotalItems);

            var stopwatch = Stopwatch.StartNew();
            var processed = 0;
            var failed = 0;
            var progressStep = Math.Max(job.TotalItems / 20, 1);

            for (var i = 0; i < job.TotalItems; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (WorkloadSimulator.ProcessItem(i, job.SimulatedWorkMicroseconds))
                {
                    processed++;
                    if (processed % progressStep == 0)
                        onProgress(processed, failed);
                }
                else
                {
                    failed++;
                }
            }

            stopwatch.Stop();
            activity?.SetTag("batch.elapsed_ms", Math.Round(stopwatch.Elapsed.TotalMilliseconds, 2));
            return new BatchExecutionReport(processed, failed, stopwatch.Elapsed.TotalMilliseconds, 1);
        }, cancellationToken);
    }
}

public sealed class BatchProcessorFactory(IEnumerable<IBatchProcessor> processors) : IBatchProcessorFactory
{
    private readonly Dictionary<BatchStrategy, IBatchProcessor> _map = processors.ToDictionary(p => p.Strategy);

    public IBatchProcessor Resolve(BatchStrategy strategy) =>
        _map.TryGetValue(strategy, out var processor)
            ? processor
            : throw new NotSupportedException($"Strategy '{strategy}' is not registered.");
}

public sealed class ChannelBatchJobQueue : IBatchJobQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateBounded<Guid>(new BoundedChannelOptions(100)
    {
        FullMode = BoundedChannelFullMode.Wait
    });

    public ValueTask EnqueueAsync(Guid jobId, CancellationToken cancellationToken = default) =>
        _channel.Writer.WriteAsync(jobId, cancellationToken);

    public async IAsyncEnumerable<Guid> DequeueAllAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var jobId in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            yield return jobId;
        }
    }
}

public sealed class BatchBackgroundWorker(
    IBatchJobQueue queue,
    IBatchJobRepository repository,
    IBatchProcessorFactory processorFactory,
    IObservabilitySnapshotService observability,
    ILogger<BatchBackgroundWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("BatchBackgroundWorker started and listening to bounded Channel queue.");

        await foreach (var jobId in queue.DequeueAllAsync(stoppingToken))
        {
            var job = await repository.GetByIdAsync(jobId, stoppingToken);
            if (job is null)
                continue;

            using var activity = TelemetryConstants.ActivitySource.StartActivity("BatchWorker.ExecuteJob");
            activity?.SetTag("batch.name", job.Name);
            activity?.SetTag("batch.strategy", job.Strategy.ToString());

            try
            {
                job.MarkRunning(activity?.TraceId.ToString());
                logger.LogInformation(
                    "Starting batch job {JobId} ({Strategy}) with {Items} items and {Parallelism} workers",
                    job.Id, job.Strategy, job.TotalItems, job.MaxDegreeOfParallelism);

                var processor = processorFactory.Resolve(job.Strategy);
                var report = await processor.ExecuteAsync(
                    job,
                    (processed, failed) => job.UpdateProgress(processed, failed),
                    stoppingToken);

                job.MarkCompleted(report.ProcessedItems, report.FailedItems, report.ElapsedMilliseconds, report.PeakWorkerThreads);
                observability.RecordBatchCompleted(report.ProcessedItems, job.ItemsPerSecond);

                logger.LogInformation(
                    "Completed batch job {JobId} in {ElapsedMs}ms ({Throughput} items/s)",
                    job.Id, job.ElapsedMilliseconds, job.ItemsPerSecond);
            }
            catch (Exception ex)
            {
                job.MarkFailed();
                activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                logger.LogError(ex, "Batch job {JobId} failed", job.Id);
            }
        }
    }
}
