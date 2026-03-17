using System.Net.Http.Headers;
using System.Net.Http.Json;
using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Application.Sync.Contracts;

namespace MES.Dashboard.Infrastructure.Sync;

public sealed class SyncApiClient(
    SyncFeatureOptions options,
    SyncResilienceService resilienceService,
    ISyncAccessTokenProvider accessTokenProvider) : ISyncApiClient, IDisposable
{
    private readonly HttpClient _httpClient = CreateHttpClient(options);

    public Task<TResponse> PostJsonAsync<TRequest, TResponse>(string relativePath, TRequest payload, CancellationToken cancellationToken = default)
    {
        return resilienceService.ExecuteAsync(relativePath, async ct =>
        {
            var token = await accessTokenProvider.GetAccessTokenAsync(ct);
            using var request = new HttpRequestMessage(HttpMethod.Post, relativePath)
            {
                Content = JsonContent.Create(payload)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                throw new InvalidOperationException($"Sync API call failed ({(int)response.StatusCode}): {body}");
            }

            var result = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: ct);
            return result ?? throw new InvalidOperationException("Sync API returned an empty response.");
        }, cancellationToken);
    }

    public Task<byte[]> PostBytesAsync<TRequest>(string relativePath, TRequest payload, CancellationToken cancellationToken = default)
    {
        return resilienceService.ExecuteAsync(relativePath, async ct =>
        {
            var token = await accessTokenProvider.GetAccessTokenAsync(ct);
            using var request = new HttpRequestMessage(HttpMethod.Post, relativePath)
            {
                Content = JsonContent.Create(payload)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                throw new InvalidOperationException($"Sync API call failed ({(int)response.StatusCode}): {body}");
            }

            return await response.Content.ReadAsByteArrayAsync(ct);
        }, cancellationToken);
    }

    public Task<AttachmentChunkUploadResponseDto> UploadAttachmentChunkAsync(Guid attachmentId, long offset, byte[] buffer, int count, CancellationToken cancellationToken = default)
    {
        return resilienceService.ExecuteAsync("attachments.upload.chunk", async ct =>
        {
            var token = await accessTokenProvider.GetAccessTokenAsync(ct);
            using var content = new ByteArrayContent(buffer, 0, count);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

            using var request = new HttpRequestMessage(HttpMethod.Put, $"api/v1/attachments/{attachmentId}/chunk?offset={offset}")
            {
                Content = content
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<AttachmentChunkUploadResponseDto>(cancellationToken: ct);
            return result ?? throw new InvalidOperationException("Upload chunk response was empty.");
        }, cancellationToken);
    }

    public Task<byte[]> DownloadAttachmentChunkAsync(Guid attachmentId, long offset, int length, CancellationToken cancellationToken = default)
    {
        return resilienceService.ExecuteAsync("attachments.download.chunk", async ct =>
        {
            var token = await accessTokenProvider.GetAccessTokenAsync(ct);
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/v1/attachments/{attachmentId}/chunk?offset={offset}&length={length}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsByteArrayAsync(ct);
        }, cancellationToken);
    }

    private static HttpClient CreateHttpClient(SyncFeatureOptions options)
    {
        var client = new HttpClient
        {
            BaseAddress = new Uri(options.SyncApiBaseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromMinutes(5)
        };

        return client;
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
