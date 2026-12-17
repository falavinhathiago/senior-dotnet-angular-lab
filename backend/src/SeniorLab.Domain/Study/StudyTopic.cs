using SeniorLab.Domain.Abstractions;

namespace SeniorLab.Domain.Study;

public sealed record DailyStudyEntry(DateOnly Date, string Notes, int MinutesSpent);

public sealed class StudyTopic : AggregateRoot
{
    private readonly List<DailyStudyEntry> _logs = [];

    public StudyTopic(
        Guid id,
        int dayNumber,
        string category,
        string title,
        string summary,
        string codeReference,
        string seniorPracticeTip,
        bool isCompleted = false)
        : base(id)
    {
        DayNumber = dayNumber;
        Category = category;
        Title = title;
        Summary = summary;
        CodeReference = codeReference;
        SeniorPracticeTip = seniorPracticeTip;
        IsCompleted = isCompleted;
    }

    public int DayNumber { get; }
    public string Category { get; }
    public string Title { get; }
    public string Summary { get; }
    public string CodeReference { get; }
    public string SeniorPracticeTip { get; }
    public bool IsCompleted { get; private set; }
    public DateTime? LastReviewedUtc { get; private set; }
    public IReadOnlyCollection<DailyStudyEntry> Logs => _logs.AsReadOnly();

    public void ToggleCompleted()
    {
        IsCompleted = !IsCompleted;
        LastReviewedUtc = DateTime.UtcNow;
    }

    public Result AddDailyLog(string notes, int minutesSpent)
    {
        if (string.IsNullOrWhiteSpace(notes))
            return Result.Failure(Error.Validation("StudyLog.EmptyNotes", "Informe o que foi praticado hoje."));
        if (minutesSpent is < 5 or > 480)
            return Result.Failure(Error.Validation("StudyLog.InvalidMinutes", "Tempo de estudo deve estar entre 5 e 480 minutos."));

        _logs.Add(new DailyStudyEntry(DateOnly.FromDateTime(DateTime.UtcNow), notes.Trim(), minutesSpent));
        LastReviewedUtc = DateTime.UtcNow;
        return Result.Success();
    }
}
