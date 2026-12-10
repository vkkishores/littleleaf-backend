namespace LittleLeaf.Application.Abstractions.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";
    public string AdminNotificationTo { get; set; } = "vkkishore.s@gmail.com";
}

/// <summary>
/// Full email message. <see cref="HtmlBody"/> is optional; when present the message is sent as multipart/alternative
/// with <see cref="TextBody"/> as the plain-text part.
/// </summary>
public sealed record EmailMessage(
    string To,
    IReadOnlyList<string> Cc,
    string Subject,
    string TextBody,
    string? HtmlBody = null);

public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default);
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
