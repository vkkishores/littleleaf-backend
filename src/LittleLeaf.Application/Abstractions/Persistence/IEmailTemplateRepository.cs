using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Application.Abstractions.Persistence;

public interface IEmailTemplateRepository
{
    Task<EmailTemplate?> GetActiveByKeyAsync(string templateKey, CancellationToken cancellationToken = default);
}
