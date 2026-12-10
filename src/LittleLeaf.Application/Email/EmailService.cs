using LittleLeaf.Application.Abstractions.Email;
using LittleLeaf.Application.Abstractions.Persistence;
using Microsoft.Extensions.Logging;

namespace LittleLeaf.Application.Email;

public sealed class EmailService : IEmailService
{
    private readonly IEmailTemplateRepository _templateRepository;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IEmailTemplateRepository templateRepository,
        IEmailSender emailSender,
        ILogger<EmailService> logger)
    {
        _templateRepository = templateRepository;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task<bool> SendTemplateAsync(
        string templateKey,
        string toEmail,
        IEnumerable<string>? ccEmails,
        IReadOnlyDictionary<string, string?> values,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                _logger.LogWarning("Email template {TemplateKey} not sent: recipient is empty", templateKey);
                return false;
            }

            var template = await _templateRepository.GetActiveByKeyAsync(templateKey, cancellationToken);
            if (template is null)
            {
                _logger.LogWarning("Email template {TemplateKey} is missing or inactive; email to {To} not sent", templateKey, toEmail);
                return false;
            }

            var subject = EmailTemplateRenderer.RenderSubject(template.Subject, values);
            var html = EmailTemplateRenderer.Render(template.HtmlBody, values, htmlEncode: true);
            var text = string.IsNullOrWhiteSpace(template.PlainTextBody)
                ? EmailTemplateRenderer.HtmlToText(html)
                : EmailTemplateRenderer.Render(template.PlainTextBody, values, htmlEncode: false);

            var cc = (ccEmails ?? Array.Empty<string>())
                .Where(e => !string.IsNullOrWhiteSpace(e) && !e.Equals(toEmail, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            await _emailSender.SendAsync(new EmailMessage(toEmail.Trim(), cc, subject, text, html), cancellationToken);
            _logger.LogInformation("Email template {TemplateKey} dispatched to {To}", templateKey, toEmail);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email template {TemplateKey} to {To}", templateKey, toEmail);
            return false;
        }
    }
}
