using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Services;

/// <summary>
/// Sends emails via SMTP using MailKit (handles STARTTLS and modern auth correctly).
/// Configuration keys (all under "Email:Smtp"):
///   Host, Port (default 587), Username, Password,
///   From (sender address), EnableSsl (default true).
///
/// Gmail: create an App Password at https://myaccount.google.com/apppasswords
/// (requires 2-Step Verification to be enabled on the account).
/// Use the 16-character App Password — NOT your regular Gmail password.
/// </summary>
public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        var host = _config["Email:Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogWarning("Email SMTP host not configured — skipping email to {To} / {Subject}", to, subject);
            return;
        }

        try
        {
            var port      = int.TryParse(_config["Email:Smtp:Port"], out var p) ? p : 587;
            var username  = _config["Email:Smtp:Username"] ?? string.Empty;
            var password  = _config["Email:Smtp:Password"] ?? string.Empty;
            var from      = _config["Email:Smtp:From"] ?? username;
            var enableSsl = !string.Equals(_config["Email:Smtp:EnableSsl"], "false", StringComparison.OrdinalIgnoreCase);

            var globalCc  = _config["Email:Notifications:GlobalCc"];
            var globalBcc = _config["Email:Notifications:GlobalBcc"];

            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(from));
            message.To.Add(MailboxAddress.Parse(to));
            if (!string.IsNullOrWhiteSpace(globalCc))
                message.Cc.Add(MailboxAddress.Parse(globalCc));
            if (!string.IsNullOrWhiteSpace(globalBcc))
                message.Bcc.Add(MailboxAddress.Parse(globalBcc));
            message.Subject = subject;
            message.Body    = new TextPart("html") { Text = htmlBody };

            using var client = new SmtpClient();

            // Port 465 → SSL/TLS directly; 587 → STARTTLS upgrade; anything else → auto
            var socketOptions = port switch
            {
                465 => SecureSocketOptions.SslOnConnect,
                587 => SecureSocketOptions.StartTls,
                _   => enableSsl ? SecureSocketOptions.Auto : SecureSocketOptions.None
            };

            await client.ConnectAsync(host, port, socketOptions, ct);
            await client.AuthenticateAsync(username, password, ct);
            await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);

            _logger.LogDebug("Email sent to {To}: {Subject}", to, subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To}: {Subject}", to, subject);
            // Never propagate — email is best-effort
        }
    }
}
