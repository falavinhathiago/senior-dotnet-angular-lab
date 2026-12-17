using Microsoft.AspNetCore.Mvc;
using SeniorLab.Application.Abstractions;
using SeniorLab.Application.BatchJobs;

namespace SeniorLab.Api.Controllers;

[ApiController]
[Route("api/v1/batches")]
public sealed class BatchJobsController(
    IQueryHandler<GetBatchJobsQuery, IReadOnlyList<BatchJobDto>> getJobsHandler,
    ICommandHandler<StartBatchJobCommand, BatchJobDto> startJobHandler) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BatchJobDto>>> List(CancellationToken cancellationToken)
    {
        var jobs = await getJobsHandler.HandleAsync(new GetBatchJobsQuery(), cancellationToken);
        return Ok(jobs);
    }

    [HttpPost]
    public async Task<ActionResult<BatchJobDto>> Start(
        [FromBody] StartBatchJobCommand command,
        CancellationToken cancellationToken)
    {
        var result = await startJobHandler.HandleAsync(command, cancellationToken);
        if (result.IsFailure)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: result.Error.Code,
                detail: result.Error.Message);
        }

        return Accepted(result.Value);
    }
}
