using System.Net.Http.Headers;
using System.Net.Http.Json;
using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Application.Sync.Contracts;

namespace MES.Dashboard.Infrastructure.Sync;

public sealed class SyncApiClient(
    SyncFeatureOptions options,
    SyncResilienceService resilienceService) : ISyncApiClient, IDisposable
{
    private readonly HttpClient _httpClient = CreateHttpClient(options);

    public Task<TResponse> PostJsonAsync<TRequest, TResponse>(string relativePath, TRequest payload, CancellationToken cancellationToken = default)
    {
        return resilienceService.ExecuteAsync(relativePath, async ct =>
        {
            using var response = await _httpClient.PostAsJsonAsync(relativePath, payload, ct);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                throw new InvalidOperationException($"Sync API call failed ({(int)response.StatusCode}): {body}");
            }

            var result = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: ct);
            return result ?? throw new InvalidOperationException("Sync API returned an empty response.");
        }, cancellationToken);
    }

    public Task<AttachmentChunkUploadResponseDto> UploadAttachmentChunkAsync(Guid attachmentId, long offset, byte[] buffer, int count, CancellationToken cancellationToken = default)
    {
        return resilienceService.ExecuteAsync("attachments.upload.chunk", async ct =>
        {
            using var content = new ByteArrayContent(buffer, 0, count);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

            using var request = new HttpRequestMessage(HttpMethod.Put, $"api/v1/attachments/{attachmentId}/chunk?offset={offset}")
            {
                Content = content
            };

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
            using var response = await _httpClient.GetAsync(
                $"api/v1/attachments/{attachmentId}/chunk?offset={offset}&length={length}",
                HttpCompletionOption.ResponseHeadersRead,
                ct);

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

        if (!string.IsNullOrWhiteSpace(options.SyncApiKey))
        {
            client.DefaultRequestHeaders.Remove(options.SyncApiKeyHeader);
            client.DefaultRequestHeaders.Add(options.SyncApiKeyHeader, options.SyncApiKey);
        }

        return client;
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
