using Microsoft.Extensions.Configuration;
using Serilog.Sinks.Http;

namespace Videx.API.Logging;

/// <summary>
/// Custom HTTP client for Serilog.Sinks.Http that ships logs to Better Stack.
/// Adds the Bearer token required by the Better Stack ingest API.
/// </summary>
public class BetterStackHttpClient : IHttpClient
{
    private readonly HttpClient _httpClient;

    public BetterStackHttpClient(string sourceToken)
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {sourceToken}");
    }

    /// <summary>Called by the sink infrastructure — no additional config needed.</summary>
    public void Configure(IConfiguration configuration) { }

    public async Task<HttpResponseMessage> PostAsync(string requestUri, Stream contentStream, CancellationToken cancellationToken)
    {
        using var content = new StreamContent(contentStream);
        content.Headers.Add("Content-Type", "application/json");
        return await _httpClient.PostAsync(requestUri, content, cancellationToken);
    }

    public void Dispose() => _httpClient.Dispose();
}
