using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class EmailTemplateRepository : RepositoryBase, IEmailTemplateRepository
{
    public EmailTemplateRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    public async Task<EmailTemplate?> GetActiveByKeyAsync(string templateKey, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            SELECT template_id AS TemplateId,
                   template_key AS TemplateKey,
                   subject AS Subject,
                   html_body AS HtmlBody,
                   plain_text_body AS PlainTextBody,
                   is_active AS IsActive,
                   created_at AS CreatedAt,
                   updated_at AS UpdatedAt
            FROM email_templates
            WHERE template_key = @templateKey
              AND is_active = TRUE
            """;

        return await conn.QuerySingleOrDefaultAsync<EmailTemplate>(
            new CommandDefinition(sql, new { templateKey }, tx, cancellationToken: cancellationToken));
    }
}
