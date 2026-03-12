using MES.Dashboard.Infrastructure.Sync;

namespace MES.Dashboard.Infrastructure.Tests;

public sealed class SyncTelemetryServiceTests
{
    [Fact]
    public void RecordRun_Success_UpdatesLastSuccessfulRunAndClearsError()
    {
        using var sut = new SyncTelemetryService();

        sut.RecordRun(TimeSpan.FromMilliseconds(125), success: false, errorSummary: "Timeout");
        sut.RecordRun(TimeSpan.FromMilliseconds(80), success: true);

        var snapshot = sut.GetSnapshot();

        Assert.Equal(2, snapshot.TotalRuns);
        Assert.Equal(1, snapshot.SuccessfulRuns);
        Assert.Equal(1, snapshot.FailedRuns);
        Assert.NotNull(snapshot.LastSuccessfulRunUtc);
        Assert.Null(snapshot.LastErrorSummary);
    }

    [Fact]
    public void RecordRun_Failure_StoresLastFailureAndErrorSummary()
    {
        using var sut = new SyncTelemetryService();

        sut.RecordRun(TimeSpan.FromMilliseconds(210), success: false, errorSummary: "SQL unavailable");

        var snapshot = sut.GetSnapshot();

        Assert.Equal(1, snapshot.TotalRuns);
        Assert.Equal(1, snapshot.FailedRuns);
        Assert.NotNull(snapshot.LastFailedRunUtc);
        Assert.Equal("SQL unavailable", snapshot.LastErrorSummary);
        Assert.Equal(210, snapshot.LastRunDurationMs);
    }
}
