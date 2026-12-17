namespace SeniorLab.Domain.BatchJobs;

public interface IBatchJobRepository
{
    Task AddAsync(BatchJob job, CancellationToken cancellationToken = default);
    Task<BatchJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BatchJob>> ListAsync(CancellationToken cancellationToken = default);
}
