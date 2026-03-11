using System.Diagnostics;
using MES.Dashboard.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace MES.Dashboard.Infrastructure.Sync;

public sealed class SyncResilienceService(
    SyncFeatureOptions options,
    ISyncTelemetryService telemetryService,
    ILogger<SyncResilienceService> logger)
{
    private readonly object _gate = new();
    private int _consecutiveFailures;
    private DateTime? _circuitOpenUntilUtc;

    public async Task<T> ExecuteAsync<T>(string operationName, Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        ThrowIfCircuitOpen();

        Exception? lastError = null;
        var maxAttempts = Math.Max(options.MaxRetryAttempts, 1);

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var stopwatch = Stopwatch.StartNew();

            try
            {
                var result = await action(cancellationToken);
                stopwatch.Stop();
                telemetryService.RecordHttpLatency(operationName, stopwatch.Elapsed, success: true);
                ResetCircuit();
                return result;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                stopwatch.Stop();
                lastError = ex;
                telemetryService.RecordHttpLatency(operationName, stopwatch.Elapsed, success: false);
                RegisterFailure();
                var delayMs = ComputeDelayMs(attempt);
                logger.LogWarning(ex, "Sync operation {OperationName} failed on attempt {Attempt}. Retrying in {DelayMs}ms.", operationName, attempt, delayMs);
                await Task.Delay(delayMs, cancellationToken);
                ThrowIfCircuitOpen();
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                lastError = ex;
                telemetryService.RecordHttpLatency(operationName, stopwatch.Elapsed, success: false);
                RegisterFailure();
                break;
            }
        }

        throw lastError ?? new InvalidOperationException($"Sync operation {operationName} failed.");
    }

    public async Task ExecuteAsync(string operationName, Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        await ExecuteAsync<object?>(operationName, async ct =>
        {
            await action(ct);
            return null;
        }, cancellationToken);
    }

    private void ThrowIfCircuitOpen()
    {
        lock (_gate)
        {
            if (_circuitOpenUntilUtc is null)
            {
                return;
            }

            if (_circuitOpenUntilUtc <= DateTime.UtcNow)
            {
                _circuitOpenUntilUtc = null;
                _consecutiveFailures = 0;
                telemetryService.RecordCircuitClosed();
                return;
            }

            telemetryService.RecordShortCircuit();
            throw new InvalidOperationException($"Sync circuit is open until {_circuitOpenUntilUtc:O}.");
        }
    }

    private void RegisterFailure()
    {
        lock (_gate)
        {
            _consecutiveFailures++;
            if (_consecutiveFailures < Math.Max(options.CircuitBreakerFailureThreshold, 1))
            {
                return;
            }

            var cooldown = TimeSpan.FromSeconds(Math.Max(options.CircuitBreakerCooldownSeconds, 5));
            _circuitOpenUntilUtc = DateTime.UtcNow.Add(cooldown);
            _consecutiveFailures = 0;
            telemetryService.RecordCircuitOpened(cooldown);
        }
    }

    private void ResetCircuit()
    {
        lock (_gate)
        {
            _consecutiveFailures = 0;
            if (_circuitOpenUntilUtc is null)
            {
                return;
            }

            _circuitOpenUntilUtc = null;
            telemetryService.RecordCircuitClosed();
        }
    }

    private int ComputeDelayMs(int attempt)
    {
        var baseDelay = Math.Max(options.InitialRetryDelayMs, 100);
        var exponential = Math.Min(baseDelay * (int)Math.Pow(2, attempt - 1), 10000);
        return exponential + Random.Shared.Next(50, 250);
    }
}
