using FluentAssertions;
using LittleLeaf.Application.Abstractions.Email;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Email;
using LittleLeaf.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;

namespace LittleLeaf.UnitTests;

public class EmailServiceTests
{
    [Fact]
    public async Task SendTemplate_RendersAndSendsHtmlAndText_WithCcWithoutDuplicateRecipient()
    {
        var repo = new FakeTemplateRepository(new EmailTemplate
        {
            TemplateKey = EmailTemplateKeys.RentalApproved,
            Subject = "Approved: {{BookTitle}}",
            HtmlBody = "<p>Hi {{RequesterName}}</p>{{#Remarks}}<p>{{Remarks}}</p>{{/Remarks}}",
            PlainTextBody = "Hi {{RequesterName}}{{#Remarks}}\n{{Remarks}}{{/Remarks}}"
        });
        var sender = new FakeEmailSender();
        var service = new EmailService(repo, sender, NullLogger<EmailService>.Instance);

        var sent = await service.SendTemplateAsync(
            EmailTemplateKeys.RentalApproved,
            "borrower@example.com",
            new[] { "owner@example.com", "BORROWER@example.com", "" },
            new Dictionary<string, string?>
            {
                ["BookTitle"] = "Atlas Shrugged",
                ["RequesterName"] = "Ravi",
                ["Remarks"] = "Pickup at 5pm <today>"
            });

        sent.Should().BeTrue();
        var message = sender.Sent.Should().ContainSingle().Subject;
        message.To.Should().Be("borrower@example.com");
        message.Cc.Should().ContainSingle().Which.Should().Be("owner@example.com");
        message.Subject.Should().Be("Approved: Atlas Shrugged");
        message.TextBody.Should().Be("Hi Ravi\nPickup at 5pm <today>");
        message.HtmlBody.Should().Be("<p>Hi Ravi</p><p>Pickup at 5pm &lt;today&gt;</p>");
    }

    [Fact]
    public async Task SendTemplate_OmitsRemarksSection_WhenNoRemarks()
    {
        var repo = new FakeTemplateRepository(new EmailTemplate
        {
            TemplateKey = EmailTemplateKeys.RentalRejected,
            Subject = "Rejected",
            HtmlBody = "<p>Declined.</p>{{#Remarks}}<p>{{Remarks}}</p>{{/Remarks}}"
        });
        var sender = new FakeEmailSender();
        var service = new EmailService(repo, sender, NullLogger<EmailService>.Instance);

        await service.SendTemplateAsync(EmailTemplateKeys.RentalRejected, "borrower@example.com", null,
            new Dictionary<string, string?> { ["Remarks"] = null });

        sender.Sent.Single().HtmlBody.Should().Be("<p>Declined.</p>");
        sender.Sent.Single().TextBody.Should().Be("Declined.");
    }

    [Fact]
    public async Task SendTemplate_ReturnsFalse_WhenTemplateMissing()
    {
        var service = new EmailService(new FakeTemplateRepository(null), new FakeEmailSender(), NullLogger<EmailService>.Instance);

        var sent = await service.SendTemplateAsync("MISSING", "someone@example.com", null,
            new Dictionary<string, string?>());

        sent.Should().BeFalse();
    }

    [Fact]
    public async Task SendTemplate_NeverThrows_WhenSenderFails()
    {
        var repo = new FakeTemplateRepository(new EmailTemplate
        {
            TemplateKey = EmailTemplateKeys.WelcomeUser,
            Subject = "Welcome",
            HtmlBody = "<p>Hi</p>"
        });
        var service = new EmailService(repo, new ThrowingEmailSender(), NullLogger<EmailService>.Instance);

        var act = () => service.SendTemplateAsync(EmailTemplateKeys.WelcomeUser, "someone@example.com", null,
            new Dictionary<string, string?>());

        (await act()).Should().BeFalse();
    }

    [Fact]
    public async Task SendTemplate_ReturnsFalse_WhenRecipientIsBlank()
    {
        var service = new EmailService(new FakeTemplateRepository(null), new FakeEmailSender(), NullLogger<EmailService>.Instance);

        var sent = await service.SendTemplateAsync(EmailTemplateKeys.WelcomeUser, " ", null,
            new Dictionary<string, string?>());

        sent.Should().BeFalse();
    }

    private sealed class FakeTemplateRepository : IEmailTemplateRepository
    {
        private readonly EmailTemplate? _template;

        public FakeTemplateRepository(EmailTemplate? template) => _template = template;

        public Task<EmailTemplate?> GetActiveByKeyAsync(string templateKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(_template is not null && _template.TemplateKey == templateKey ? _template : null);
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        public List<EmailMessage> Sent { get; } = new();

        public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default) =>
            SendAsync(new EmailMessage(toEmail, Array.Empty<string>(), subject, body), cancellationToken);

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            Sent.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingEmailSender : IEmailSender
    {
        public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("SMTP down");

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("SMTP down");
    }
}
