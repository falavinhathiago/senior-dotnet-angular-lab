using Microsoft.AspNetCore.Mvc;
using SeniorLab.Application.Abstractions;

namespace SeniorLab.Api.Controllers;

[ApiController]
[Route("api/v1/observability")]
public sealed class ObservabilityController(IObservabilitySnapshotService observabilityService) : ControllerBase
{
    [HttpGet]
    public ActionResult<ObservabilitySnapshotDto> GetSnapshot() =>
        Ok(observabilityService.GetSnapshot());
}
