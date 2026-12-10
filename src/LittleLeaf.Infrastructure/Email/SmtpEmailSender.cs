using System.Net;
using System.Net.Mail;
using System.Text;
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

    public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
        => SendAsync(new EmailMessage(toEmail, Array.Empty<string>(), subject, body), cancellationToken);

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var host = _configuration["Email:SmtpHost"];
        var from = ResolveFrom();

        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogInformation(
                "SMTP not configured (Email:SmtpHost is empty). Would send email from {From} to {To} cc {Cc} | Subject: {Subject} | Body: {Body}",
                from,
                message.To,
                string.Join(", ", message.Cc),
                message.Subject,
                message.TextBody);
            return;
        }

        var port = int.TryParse(_configuration["Email:SmtpPort"], out var parsedPort) ? parsedPort : 587;
        var username = _configuration["Email:Username"];
        var password = _configuration["Email:Password"];
        var enableSsl = !string.Equals(_configuration["Email:EnableSsl"], "false", StringComparison.OrdinalIgnoreCase);

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl
        };

        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new NetworkCredential(username, password);

        using var mail = new MailMessage
        {
            From = new MailAddress(from),
            Subject = message.Subject,
            SubjectEncoding = Encoding.UTF8,
            Body = message.TextBody,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false
        };
        mail.To.Add(message.To);
        foreach (var cc in message.Cc)
        {
            if (!string.IsNullOrWhiteSpace(cc))
                mail.CC.Add(cc);
        }

        if (!string.IsNullOrWhiteSpace(message.HtmlBody))
        {
            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
                message.HtmlBody, Encoding.UTF8, "text/html"));
        }

        try
        {
            await client.SendMailAsync(mail, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To} with subject {Subject}", message.To, message.Subject);
        }
    }

    private string ResolveFrom()
    {
        var configuredFrom = _configuration["Email:From"];
        if (!string.IsNullOrWhiteSpace(configuredFrom))
            return configuredFrom;

        var username = _configuration["Email:Username"];
        return !string.IsNullOrWhiteSpace(username) ? username : "venkat.streamer@gmail.com";
    }
}
