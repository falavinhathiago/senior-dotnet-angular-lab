namespace SeniorLab.Domain.Study;

public interface IStudyTopicRepository
{
    Task<IReadOnlyList<StudyTopic>> ListAsync(CancellationToken cancellationToken = default);
    Task<StudyTopic?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
