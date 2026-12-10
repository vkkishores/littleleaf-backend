using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class CommunityRequestRepository : RepositoryBase, ICommunityRequestRepository
{
    public CommunityRequestRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    private const string SelectSql = """
        SELECT request_id AS RequestId,
               requested_by_user_id AS RequestedByUserId,
               name AS Name,
               description AS Description,
               address_line1 AS AddressLine1,
               city AS City,
               state AS State,
               postal_code AS PostalCode,
               country AS Country,
               latitude AS Latitude,
               longitude AS Longitude,
               status AS Status,
               created_at AS CreatedAt,
               reviewed_at AS ReviewedAt,
               reviewed_by_user_id AS ReviewedByUserId
        FROM community_requests
        """;

    public async Task<CommunityRequest> InsertAsync(CommunityRequest request, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO community_requests (
                request_id, requested_by_user_id, name, description, address_line1, city, state,
                postal_code, country, latitude, longitude, status, created_at, reviewed_at, reviewed_by_user_id)
            VALUES (
                @RequestId, @RequestedByUserId, @Name, @Description, @AddressLine1, @City, @State,
                @PostalCode, @Country, @Latitude, @Longitude, @Status, @CreatedAt, @ReviewedAt, @ReviewedByUserId)
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, request, tx, cancellationToken: cancellationToken));
        return request;
    }

    public async Task<CommunityRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<CommunityRequest>(new CommandDefinition(
            SelectSql + " WHERE request_id = @requestId",
            new { requestId },
            tx,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<CommunityRequest>> GetAllAsync(string? status = null, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(status))
        {
            var items = await conn.QueryAsync<CommunityRequest>(new CommandDefinition(
                SelectSql + " ORDER BY created_at DESC",
                transaction: tx,
                cancellationToken: cancellationToken));
            return items.ToList();
        }

        var filtered = await conn.QueryAsync<CommunityRequest>(new CommandDefinition(
            SelectSql + " WHERE status = @status ORDER BY created_at DESC",
            new { status = status.Trim().ToUpperInvariant() },
            tx,
            cancellationToken: cancellationToken));
        return filtered.ToList();
    }

    public async Task UpdateAsync(CommunityRequest request, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE community_requests SET
                status = @Status,
                reviewed_at = @ReviewedAt,
                reviewed_by_user_id = @ReviewedByUserId
            WHERE request_id = @RequestId
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, request, tx, cancellationToken: cancellationToken));
    }
}
