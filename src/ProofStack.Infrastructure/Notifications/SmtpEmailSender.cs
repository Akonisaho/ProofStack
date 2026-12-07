using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProofStack.Application.Notifications;

namespace ProofStack.Infrastructure.Notifications;

/// <summary>Local dev / demo only: sends through Mailpit (docker-compose), no auth, no TLS.
/// STUB(HP-004): swap for a real provider (and secrets, not plain SMTP) before any real deployment.</summary>
public class SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        var host = configuration["Smtp:Host"] ?? "localhost";
        var port = configuration.GetValue<int?>("Smtp:Port") ?? 1025;

        // TLS is on unless explicitly disabled; the local Mailpit sink has no TLS, so the dev
        // configuration sets Smtp:EnableSsl=false and only loopback hosts default to plain SMTP.
        var isLoopback = host is "localhost" or "127.0.0.1" or "::1";
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = configuration.GetValue<bool?>("Smtp:EnableSsl") ?? !isLoopback,
        };
        using var message = new MailMessage("no-reply@proofstack.test", toEmail, subject, htmlBody) { IsBodyHtml = true };

        try
        {
            await client.SendMailAsync(message, cancellationToken);
        }
        catch (SmtpException ex)
        {
            // Never let a flaky local mail sink break register/forgot-password in a demo.
            logger.LogWarning(ex, "Failed to send email to recipient; continuing.");
        }
    }
}
