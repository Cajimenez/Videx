using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Services;

/// <summary>
/// Sends emails via Resend HTTP API (https://resend.com).
/// Configuration keys:
///   Email:Smtp:Password  → Resend API key (re_...)
///   Email:Smtp:From      → sender address (e.g. support@videxcr.com)
/// </summary>
public class ResendEmailService : IEmailService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<ResendEmailService> _logger;

    public ResendEmailService(
        IHttpClientFactory httpClientFactory,
        IConfiguration config,
        ILogger<ResendEmailService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        var apiKey = _config["Email:Smtp:Password"];
        var from   = _config["Email:Smtp:From"] ?? "support@videxcr.com";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogWarning("Resend API key not configured — skipping email to {To}", to);
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("Resend");
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);

            var globalCc  = _config["Email:Notifications:GlobalCc"];
            var globalBcc = _config["Email:Notifications:GlobalBcc"];

            var payload = new
            {
                from,
                to      = new[] { to },
                cc      = string.IsNullOrWhiteSpace(globalCc)  ? null : new[] { globalCc },
                bcc     = string.IsNullOrWhiteSpace(globalBcc) ? null : new[] { globalBcc },
                subject,
                html    = htmlBody
            };

            var json    = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync("https://api.resend.com/emails", content, ct);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogDebug("Email sent via Resend to {To}: {Subject}", to, subject);
            }
            else
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("Resend API error {Status} sending to {To}: {Body}",
                    response.StatusCode, to, body);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email via Resend to {To}: {Subject}", to, subject);
            // Never propagate — email is best-effort
        }
    }
}
