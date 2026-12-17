using Microsoft.AspNetCore.Mvc;
using SeniorLab.Application.Abstractions;
using SeniorLab.Application.Study;

namespace SeniorLab.Api.Controllers;

public sealed record AddStudyLogRequest(string Notes, int MinutesSpent);

[ApiController]
[Route("api/v1/study")]
public sealed class StudyController(
    IQueryHandler<GetStudyTopicsQuery, IReadOnlyList<StudyTopicDto>> getTopicsHandler,
    ICommandHandler<ToggleStudyTopicCommand, StudyTopicDto> toggleHandler,
    ICommandHandler<AddDailyStudyLogCommand, StudyTopicDto> addLogHandler) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StudyTopicDto>>> List(CancellationToken cancellationToken)
    {
        var topics = await getTopicsHandler.HandleAsync(new GetStudyTopicsQuery(), cancellationToken);
        return Ok(topics);
    }

    [HttpPost("{id:guid}/toggle")]
    public async Task<ActionResult<StudyTopicDto>> Toggle(Guid id, CancellationToken cancellationToken)
    {
        var result = await toggleHandler.HandleAsync(new ToggleStudyTopicCommand(id), cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(statusCode: StatusCodes.Status404NotFound, title: result.Error.Code, detail: result.Error.Message);
    }

    [HttpPost("{id:guid}/logs")]
    public async Task<ActionResult<StudyTopicDto>> AddLog(
        Guid id,
        [FromBody] AddStudyLogRequest request,
        CancellationToken cancellationToken)
    {
        var result = await addLogHandler.HandleAsync(
            new AddDailyStudyLogCommand(id, request.Notes, request.MinutesSpent),
            cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : Problem(statusCode: StatusCodes.Status400BadRequest, title: result.Error.Code, detail: result.Error.Message);
    }
}
