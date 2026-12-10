using System.Net;
using System.Net.Mail;
using LittleLeaf.Application.Abstractions.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace LittleLeaf.Infrastructure.Email;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        var host = _configuration["Email:SmtpHost"];
        var configuredFrom = _configuration["Email:From"];
        var username = _configuration["Email:Username"];
        var from = !string.IsNullOrWhiteSpace(configuredFrom)
            ? configuredFrom
            : !string.IsNullOrWhiteSpace(username)
                ? username
                : "venkat.streamer@gmail.com";

        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogInformation(
                "SMTP not configured (Email:SmtpHost is empty). Would send email from {From} to {To} | Subject: {Subject} | Body: {Body}",
                from,
                toEmail,
                subject,
                body);
            return;
        }

        var port = int.TryParse(_configuration["Email:SmtpPort"], out var parsedPort) ? parsedPort : 587;
        var password = _configuration["Email:Password"];
        var enableSsl = !string.Equals(_configuration["Email:EnableSsl"], "false", StringComparison.OrdinalIgnoreCase);

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl
        };

        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new NetworkCredential(username, password);

        using var message = new MailMessage(from, toEmail, subject, body);
        try
        {
            await client.SendMailAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To} with subject {Subject}", toEmail, subject);
        }
    }
}
