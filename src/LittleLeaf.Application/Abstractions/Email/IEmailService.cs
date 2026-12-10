namespace LittleLeaf.Application.Abstractions.Email;

/// <summary>
/// Sends emails built from database-backed templates. Never throws: failures are logged and reported as false,
/// so callers (login, rental create/approve/reject) are never failed or rolled back because of email.
/// </summary>
public interface IEmailService
{
    Task<bool> SendTemplateAsync(
        string templateKey,
        string toEmail,
        IEnumerable<string>? ccEmails,
        IReadOnlyDictionary<string, string?> values,
        CancellationToken cancellationToken = default);
}
