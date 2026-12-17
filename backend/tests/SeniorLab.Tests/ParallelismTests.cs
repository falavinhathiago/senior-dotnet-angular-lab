using FluentAssertions;
using SeniorLab.Domain.BatchJobs;
using SeniorLab.Infrastructure.Parallelism;

namespace SeniorLab.Tests;

public sealed class ParallelismTests
{
    [Theory]
    [InlineData(BatchStrategy.ChannelPipeline, 8)]
    [InlineData(BatchStrategy.ParallelForEachAsync, 8)]
    [InlineData(BatchStrategy.SequentialBaseline, 1)]
    public async Task BatchProcessors_Should_Process_All_Items_Without_DataRaces(BatchStrategy strategy, int parallelism)
    {
        var factory = new BatchProcessorFactory([
            new ChannelBatchProcessor(),
            new ParallelForEachBatchProcessor(),
            new SequentialBatchProcessor()
        ]);

        var job = BatchJob.Create("Test Job", 1500, parallelism, strategy, simulatedWorkMicroseconds: 5).Value;
        var processor = factory.Resolve(strategy);

        var lastReported = 0;
        var report = await processor.ExecuteAsync(job, (p, _) => lastReported = Math.Max(lastReported, p), CancellationToken.None);

        report.ProcessedItems.Should().Be(1500);
        report.FailedItems.Should().Be(0);
        report.ElapsedMilliseconds.Should().BeGreaterThan(0);
        lastReported.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task ChannelBatchProcessor_Should_Respect_CancellationToken()
    {
        var processor = new ChannelBatchProcessor();
        var job = BatchJob.Create("Cancelled Job", 50_000, 4, BatchStrategy.ChannelPipeline, simulatedWorkMicroseconds: 100).Value;
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var act = async () => await processor.ExecuteAsync(job, (_, _) => { }, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
