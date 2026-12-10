namespace LittleLeaf.Application.Abstractions.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";
    public string AdminNotificationTo { get; set; } = "vkkishore.s@gmail.com";
}

public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default);
}
