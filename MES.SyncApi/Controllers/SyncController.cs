using Asp.Versioning;
using MES.SyncApi.Contracts;
using MES.SyncApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace MES.SyncApi.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Authorize(Policy = "SyncAccess")]
[Route("api/v{version:apiVersion}/sync")]
[Route("sync")]
public sealed class SyncController(
    ISyncPushService syncPushService,
    ISyncPullService syncPullService,
    ISyncApiTelemetryService telemetryService) : ControllerBase
{
    [HttpPost("push")]
    [ProducesResponseType(typeof(SyncPushResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SyncPushResponseDto>> Push([FromBody] SyncPushRequestDto request, CancellationToken cancellationToken)
    {
        if (request.Changes.Count == 0)
        {
            return BadRequest("At least one change is required.");
        }

        try
        {
            var stopwatch = Stopwatch.StartNew();
            var response = await syncPushService.PushTasksAsync(request, cancellationToken);
            stopwatch.Stop();
            telemetryService.RecordPushBatch(stopwatch.Elapsed);

            foreach (var result in response.Results)
            {
                if (result.Outcome == SyncOutcomes.Conflict)
                {
                    telemetryService.RecordConflict();
                }
                else if (result.Outcome == SyncOutcomes.Rejected)
                {
                    telemetryService.RecordRejection();
                }
            }

            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("pull")]
    [ProducesResponseType(typeof(SyncPullResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SyncPullResponseDto>> Pull([FromBody] SyncPullRequestDto request, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = await syncPullService.PullTasksAsync(request, cancellationToken);
        stopwatch.Stop();
        telemetryService.RecordPull(stopwatch.Elapsed);
        return Ok(response);
    }
}
