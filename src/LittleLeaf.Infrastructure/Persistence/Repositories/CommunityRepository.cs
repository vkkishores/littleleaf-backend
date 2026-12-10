using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class CommunityRepository : RepositoryBase, ICommunityRepository
{
    public CommunityRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    private const string SelectSql = """
        SELECT community_id AS CommunityId,
               name AS Name,
               description AS Description,
               address_line1 AS AddressLine1,
               city AS City,
               state AS State,
               postal_code AS PostalCode,
               country AS Country,
               latitude AS Latitude,
               longitude AS Longitude,
               is_active AS IsActive,
               created_at AS CreatedAt
        FROM communities
        """;

    public async Task<IReadOnlyList<Community>> GetActiveAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(search))
        {
            var items = await conn.QueryAsync<Community>(new CommandDefinition(
                SelectSql + " WHERE is_active = TRUE ORDER BY name ASC",
                transaction: tx,
                cancellationToken: cancellationToken));
            return items.ToList();
        }

        var pattern = $"%{search.Trim()}%";
        var filtered = await conn.QueryAsync<Community>(new CommandDefinition(
            SelectSql + " WHERE is_active = TRUE AND (name ILIKE @pattern OR city ILIKE @pattern) ORDER BY name ASC",
            new { pattern },
            tx,
            cancellationToken: cancellationToken));
        return filtered.ToList();
    }

    public async Task<Community?> GetByIdAsync(Guid communityId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<Community>(new CommandDefinition(
            SelectSql + " WHERE community_id = @communityId",
            new { communityId },
            tx,
            cancellationToken: cancellationToken));
    }

    public async Task<Community?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<Community>(new CommandDefinition(
            SelectSql + " WHERE LOWER(name) = LOWER(@name)",
            new { name },
            tx,
            cancellationToken: cancellationToken));
    }

    public async Task<Community> InsertAsync(Community community, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO communities (
                community_id, name, description, address_line1, city, state, postal_code,
                country, latitude, longitude, is_active, created_at)
            VALUES (
                @CommunityId, @Name, @Description, @AddressLine1, @City, @State, @PostalCode,
                @Country, @Latitude, @Longitude, @IsActive, @CreatedAt)
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, community, tx, cancellationToken: cancellationToken));
        return community;
    }
}
