namespace Videx.Application.Interfaces.Services;

public interface IEmailService
{
    /// <summary>Sends an HTML email. Failures are swallowed and logged — never throws.</summary>
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default);
}
