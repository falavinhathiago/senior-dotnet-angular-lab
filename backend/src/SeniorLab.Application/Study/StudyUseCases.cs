using SeniorLab.Application.Abstractions;
using SeniorLab.Domain.Abstractions;
using SeniorLab.Domain.Study;

namespace SeniorLab.Application.Study;

public sealed record GetStudyTopicsQuery : IQuery<IReadOnlyList<StudyTopicDto>>;
public sealed record ToggleStudyTopicCommand(Guid TopicId) : ICommand<StudyTopicDto>;
public sealed record AddDailyStudyLogCommand(Guid TopicId, string Notes, int MinutesSpent) : ICommand<StudyTopicDto>;

public sealed record DailyStudyEntryDto(string Date, string Notes, int MinutesSpent);

public sealed record StudyTopicDto(
    Guid Id,
    int DayNumber,
    string Category,
    string Title,
    string Summary,
    string CodeReference,
    string SeniorPracticeTip,
    bool IsCompleted,
    DateTime? LastReviewedUtc,
    IReadOnlyList<DailyStudyEntryDto> Logs)
{
    public static StudyTopicDto FromDomain(StudyTopic topic) => new(
        topic.Id,
        topic.DayNumber,
        topic.Category,
        topic.Title,
        topic.Summary,
        topic.CodeReference,
        topic.SeniorPracticeTip,
        topic.IsCompleted,
        topic.LastReviewedUtc,
        topic.Logs
            .OrderByDescending(l => l.Date)
            .Select(l => new DailyStudyEntryDto(l.Date.ToString("yyyy-MM-dd"), l.Notes, l.MinutesSpent))
            .ToList());
}

public sealed class GetStudyTopicsHandler(IStudyTopicRepository repository)
    : IQueryHandler<GetStudyTopicsQuery, IReadOnlyList<StudyTopicDto>>
{
    public async Task<IReadOnlyList<StudyTopicDto>> HandleAsync(GetStudyTopicsQuery query, CancellationToken cancellationToken = default)
    {
        var topics = await repository.ListAsync(cancellationToken);
        return topics.OrderBy(t => t.DayNumber).Select(StudyTopicDto.FromDomain).ToList();
    }
}

public sealed class ToggleStudyTopicHandler(IStudyTopicRepository repository)
    : ICommandHandler<ToggleStudyTopicCommand, StudyTopicDto>
{
    public async Task<Result<StudyTopicDto>> HandleAsync(ToggleStudyTopicCommand command, CancellationToken cancellationToken = default)
    {
        var topic = await repository.GetByIdAsync(command.TopicId, cancellationToken);
        if (topic is null)
            return Result.Failure<StudyTopicDto>(Error.NotFound("StudyTopic.NotFound", "Tópico de estudo não encontrado."));

        topic.ToggleCompleted();
        return Result.Success(StudyTopicDto.FromDomain(topic));
    }
}

public sealed class AddDailyStudyLogHandler(IStudyTopicRepository repository)
    : ICommandHandler<AddDailyStudyLogCommand, StudyTopicDto>
{
    public async Task<Result<StudyTopicDto>> HandleAsync(AddDailyStudyLogCommand command, CancellationToken cancellationToken = default)
    {
        var topic = await repository.GetByIdAsync(command.TopicId, cancellationToken);
        if (topic is null)
            return Result.Failure<StudyTopicDto>(Error.NotFound("StudyTopic.NotFound", "Tópico de estudo não encontrado."));

        var result = topic.AddDailyLog(command.Notes, command.MinutesSpent);
        if (result.IsFailure)
            return Result.Failure<StudyTopicDto>(result.Error);

        return Result.Success(StudyTopicDto.FromDomain(topic));
    }
}
