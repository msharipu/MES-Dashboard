using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Infrastructure.Sync;

namespace MES.Dashboard.Infrastructure.Tests;

public sealed class ClientCredentialsAccessTokenProviderTests
{
    [Fact]
    public async Task GetAccessTokenAsync_ReturnsStaticToken_WhenConfigured()
    {
        var options = new SyncFeatureOptions
        {
            StaticAccessToken = "static-token"
        };

        using var provider = new ClientCredentialsAccessTokenProvider(options, new StubClientSecretProvider(null));
        var token = await provider.GetAccessTokenAsync();

        Assert.Equal("static-token", token);
    }

    [Fact]
    public async Task GetAccessTokenAsync_Throws_WhenClientCredentialsFlowIsIncomplete()
    {
        var options = new SyncFeatureOptions
        {
            SyncClientId = "maui-dashboard",
            SyncTokenEndpoint = string.Empty
        };

        using var provider = new ClientCredentialsAccessTokenProvider(options, new StubClientSecretProvider("secret"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetAccessTokenAsync());
        Assert.Contains("token endpoint", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class StubClientSecretProvider(string? secret) : ISyncClientSecretProvider
    {
        public Task<string?> GetClientSecretAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(secret);
        }
    }
}
