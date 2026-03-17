using Asp.Versioning;
using MES.Dashboard.Application.Operations.Genealogy.Contracts;
using MES.SyncApi.Services.Genealogy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MES.SyncApi.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Authorize(Policy = "SyncAccess")]
[Route("api/v{version:apiVersion}/genealogy")]
[Route("genealogy")]
public sealed class LotGenealogyController(
    IGenealogyInputResolutionService inputResolutionService,
    IGenealogyTraversalService traversalService,
    IGenealogyExportService exportService,
    ILogger<LotGenealogyController> logger) : ControllerBase
{
    [HttpPost("resolve")]
    [ProducesResponseType(typeof(LotGenealogyResolveResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LotGenealogyResolveResponse>> Resolve([FromBody] LotGenealogySearchRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await inputResolutionService.ResolveAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected genealogy resolve failure. SearchType={SearchType} SearchValue={SearchValue}", request.SearchType, request.SearchValue);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Genealogy resolution failed unexpectedly." });
        }
    }

    [HttpPost("tree")]
    [ProducesResponseType(typeof(LotGenealogyTreeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LotGenealogyTreeResponse>> Tree([FromBody] LotGenealogySearchRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await traversalService.BuildTreeAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected genealogy tree failure. SearchType={SearchType} SearchValue={SearchValue}", request.SearchType, request.SearchValue);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Genealogy tree retrieval failed unexpectedly." });
        }
    }

    [HttpPost("export")]
    [Produces("text/csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Export([FromBody] LotGenealogyExportRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var fileContent = await exportService.ExportCsvAsync(request, cancellationToken);
            var sanitizedValue = string.IsNullOrWhiteSpace(request.SearchValue)
                ? "genealogy"
                : request.SearchValue.Trim().Replace(" ", "_");
            var fileName = $"lot-genealogy-{sanitizedValue}-{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
            return File(fileContent, "text/csv", fileName);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected genealogy export failure. SearchType={SearchType} SearchValue={SearchValue}", request.SearchType, request.SearchValue);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Genealogy export failed unexpectedly." });
        }
    }
}
