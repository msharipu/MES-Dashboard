using Asp.Versioning;
using MES.SyncApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MES.SyncApi.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Authorize(Policy = "SyncAccess")]
[Route("api/v{version:apiVersion}/ops")]
[Route("ops")]
public sealed class OperationsController(ISyncApiTelemetryService telemetryService) : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType(typeof(SyncApiTelemetrySnapshot), StatusCodes.Status200OK)]
    public ActionResult<SyncApiTelemetrySnapshot> Summary()
    {
        return Ok(telemetryService.GetSnapshot());
    }
}
