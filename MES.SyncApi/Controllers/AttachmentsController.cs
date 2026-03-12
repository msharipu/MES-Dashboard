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
[Route("api/v{version:apiVersion}/attachments")]
[Route("attachments")]
public sealed class AttachmentsController(
    IAttachmentTransferService attachmentTransferService,
    ISyncApiTelemetryService telemetryService) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(AttachmentRegisterResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AttachmentRegisterResponseDto>> Register([FromBody] AttachmentRegisterRequestDto request, CancellationToken cancellationToken)
    {
        try
        {
            var stopwatch = Stopwatch.StartNew();
            var response = await attachmentTransferService.RegisterAsync(request, cancellationToken);
            stopwatch.Stop();
            telemetryService.RecordAttachmentRegister(stopwatch.Elapsed);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{attachmentId:guid}/chunk")]
    [ProducesResponseType(typeof(AttachmentChunkUploadResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AttachmentChunkUploadResponseDto>> UploadChunk(Guid attachmentId, [FromQuery] long offset, CancellationToken cancellationToken)
    {
        try
        {
            var stopwatch = Stopwatch.StartNew();
            var response = await attachmentTransferService.UploadChunkAsync(attachmentId, offset, Request.Body, cancellationToken);
            stopwatch.Stop();
            telemetryService.RecordAttachmentUpload(stopwatch.Elapsed);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{attachmentId:guid}/chunk")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DownloadChunk(Guid attachmentId, [FromQuery] long offset, [FromQuery] int length, CancellationToken cancellationToken)
    {
        try
        {
            var stopwatch = Stopwatch.StartNew();
            var (stream, mimeType, fileName, bytesRead) = await attachmentTransferService.DownloadChunkAsync(attachmentId, offset, length, cancellationToken);
            stopwatch.Stop();
            telemetryService.RecordAttachmentDownload(stopwatch.Elapsed, bytesRead);
            Response.ContentLength = bytesRead;
            return File(stream, mimeType, fileName, enableRangeProcessing: false);
        }
        catch (Exception ex) when (ex is InvalidOperationException || ex is FileNotFoundException)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
