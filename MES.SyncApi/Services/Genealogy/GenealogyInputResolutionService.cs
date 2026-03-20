using MES.Dashboard.Application.Operations.Genealogy.Contracts;
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace MES.SyncApi.Services.Genealogy;

public sealed class GenealogyInputResolutionService(
    IGenealogyQueryService queryService,
    ILogger<GenealogyInputResolutionService> logger) : IGenealogyInputResolutionService
{
    public const string ContextName = GenealogyServiceContexts.InputResolution;

    public Task ValidateRequestAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.SearchValue))
        {
            throw new InvalidOperationException("Search value is required.");
        }

        if (request.SearchValue.Trim().Length > 120)
        {
            throw new InvalidOperationException("Search value is too long. Use 120 characters or fewer.");
        }

        if (request.MaxDepth is <= 0)
        {
            throw new InvalidOperationException("MaxDepth must be greater than zero when specified.");
        }

        return Task.CompletedTask;
    }

    public async Task<LotGenealogyResolveResponse> ResolveAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(request, cancellationToken);

        var normalizedSearchValue = request.SearchValue.Trim();
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation(
            "Resolving genealogy request. SearchType={SearchType} SearchValue={SearchValue}",
            request.SearchType,
            normalizedSearchValue);

        var resolved = request.SearchType switch
        {
            GenealogySearchType.LotId => await queryService.ResolveLotIdAsync(normalizedSearchValue, cancellationToken),
            GenealogySearchType.WaferId => await queryService.ResolveWaferIdAsync(normalizedSearchValue, cancellationToken),
            GenealogySearchType.BoxId => await queryService.ResolveBoxIdAsync(normalizedSearchValue, cancellationToken),
            _ => throw new InvalidOperationException($"Unsupported search type '{request.SearchType}'.")
        };

        if (resolved is null)
        {
            stopwatch.Stop();
            logger.LogWarning(
                "Genealogy resolve returned no lot. SearchType={SearchType} SearchValue={SearchValue} DurationMs={DurationMs}",
                request.SearchType,
                normalizedSearchValue,
                stopwatch.ElapsedMilliseconds);

            return new LotGenealogyResolveResponse
            {
                SearchType = request.SearchType,
                SearchValue = normalizedSearchValue,
                Warnings =
                [
                    CreateNotFoundWarning(request.SearchType, normalizedSearchValue)
                ]
            };
        }

        stopwatch.Stop();
        logger.LogInformation(
            "Genealogy resolve completed. SearchType={SearchType} SearchValue={SearchValue} ResolvedLotId={ResolvedLotId} ResolvedOperId={ResolvedOperId} DurationMs={DurationMs}",
            request.SearchType,
            normalizedSearchValue,
            resolved.ResolvedLotId,
            resolved.ResolvedOperId,
            stopwatch.ElapsedMilliseconds);

        return new LotGenealogyResolveResponse
        {
            SearchType = request.SearchType,
            SearchValue = normalizedSearchValue,
            ResolvedLotId = resolved.ResolvedLotId,
            ResolvedOperId = resolved.ResolvedOperId,
            ResolvedCustomerId = resolved.ResolvedCustomerId
        };
    }

    private static LotGenealogyWarningDto CreateNotFoundWarning(GenealogySearchType searchType, string searchValue)
    {
        return searchType switch
        {
            GenealogySearchType.LotId => new LotGenealogyWarningDto
            {
                Code = GenealogyWarningCode.LotNotFound,
                Message = $"Lot '{searchValue}' was not found."
            },
            GenealogySearchType.WaferId => new LotGenealogyWarningDto
            {
                Code = GenealogyWarningCode.WaferNotFound,
                Message = $"Wafer/panel/sub-panel identifier '{searchValue}' was not found."
            },
            GenealogySearchType.BoxId => new LotGenealogyWarningDto
            {
                Code = GenealogyWarningCode.BoxNotFound,
                Message = $"Box identifier '{searchValue}' was not found."
            },
            _ => new LotGenealogyWarningDto
            {
                Code = GenealogyWarningCode.None,
                Message = "The search value was not found."
            }
        };
    }
}
