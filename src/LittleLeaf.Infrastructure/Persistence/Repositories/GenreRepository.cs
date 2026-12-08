using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class GenreRepository : RepositoryBase, IGenreRepository
{
    public GenreRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    public async Task<IReadOnlyList<Genre>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            SELECT genre_id AS GenreId,
                   name AS Name,
                   is_active AS IsActive,
                   display_order AS DisplayOrder,
                   created_at AS CreatedAt
            FROM genres
            WHERE is_active = TRUE
            ORDER BY display_order ASC, name ASC
            """;

        var items = await conn.QueryAsync<Genre>(
            new CommandDefinition(sql, transaction: tx, cancellationToken: cancellationToken));
        return items.ToList();
    }
}
