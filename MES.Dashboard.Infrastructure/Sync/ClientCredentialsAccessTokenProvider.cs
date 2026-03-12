using System.Net.Http.Json;
using System.Text.Json.Serialization;
using MES.Dashboard.Application.Interfaces.Services;

namespace MES.Dashboard.Infrastructure.Sync;

public sealed class ClientCredentialsAccessTokenProvider(
    SyncFeatureOptions options,
    ISyncClientSecretProvider clientSecretProvider) : ISyncAccessTokenProvider, IDisposable
{
    private static readonly TimeSpan ExpirySkew = TimeSpan.FromMinutes(1);

    private readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };
    private readonly SemaphoreSlim _gate = new(1, 1);

    private TokenCacheEntry? _cachedToken;

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(options.StaticAccessToken))
        {
            return options.StaticAccessToken;
        }

        if (_cachedToken is not null && _cachedToken.ExpiresAtUtc > DateTimeOffset.UtcNow.Add(ExpirySkew))
        {
            return _cachedToken.AccessToken;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_cachedToken is not null && _cachedToken.ExpiresAtUtc > DateTimeOffset.UtcNow.Add(ExpirySkew))
            {
                return _cachedToken.AccessToken;
            }

            if (string.IsNullOrWhiteSpace(options.SyncTokenEndpoint))
            {
                throw new InvalidOperationException("Sync token endpoint is not configured.");
            }

            if (string.IsNullOrWhiteSpace(options.SyncClientId))
            {
                throw new InvalidOperationException("Sync client id is not configured.");
            }

            var secret = await clientSecretProvider.GetClientSecretAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException("Sync client secret is not configured. Populate SecureStorage or Sync:SyncClientSecret for development only.");
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, options.SyncTokenEndpoint)
            {
                Content = new FormUrlEncodedContent(BuildTokenRequest(secret))
            };

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new InvalidOperationException($"Token endpoint call failed ({(int)response.StatusCode}): {body}");
            }

            var payload = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException("Token endpoint returned an empty response.");

            if (string.IsNullOrWhiteSpace(payload.AccessToken))
            {
                throw new InvalidOperationException("Token endpoint did not return an access token.");
            }

            var expiresIn = payload.ExpiresIn > 0 ? payload.ExpiresIn : 300;
            _cachedToken = new TokenCacheEntry(
                payload.AccessToken,
                DateTimeOffset.UtcNow.AddSeconds(expiresIn));

            return _cachedToken.AccessToken;
        }
        finally
        {
            _gate.Release();
        }
    }

    private IEnumerable<KeyValuePair<string, string>> BuildTokenRequest(string clientSecret)
    {
        yield return new("grant_type", "client_credentials");
        yield return new("client_id", options.SyncClientId);
        yield return new("client_secret", clientSecret);

        if (!string.IsNullOrWhiteSpace(options.SyncScope))
        {
            yield return new("scope", options.SyncScope);
        }

        if (!string.IsNullOrWhiteSpace(options.SyncAudience))
        {
            yield return new("audience", options.SyncAudience);
        }
    }

    public void Dispose()
    {
        _gate.Dispose();
        _httpClient.Dispose();
    }

    private sealed record TokenCacheEntry(string AccessToken, DateTimeOffset ExpiresAtUtc);

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }
}
