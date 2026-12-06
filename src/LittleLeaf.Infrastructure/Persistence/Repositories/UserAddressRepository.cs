using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class UserAddressRepository : RepositoryBase, IUserAddressRepository
{
    public UserAddressRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    private const string SelectSql = """
        SELECT address_id AS AddressId, user_id AS UserId, address_line1 AS AddressLine1, address_line2 AS AddressLine2,
               city AS City, state AS State, country AS Country, postal_code AS PostalCode,
               latitude AS Latitude, longitude AS Longitude, is_default AS IsDefault,
               created_at AS CreatedAt, updated_at AS UpdatedAt
        FROM user_addresses
        """;

    public async Task<UserAddress?> GetByIdAsync(Guid addressId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var sql = SelectSql + " WHERE address_id = @addressId";
        return await conn.QuerySingleOrDefaultAsync<UserAddress>(new CommandDefinition(sql, new { addressId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<UserAddress>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var sql = SelectSql + " WHERE user_id = @userId ORDER BY is_default DESC, created_at DESC";
        var items = await conn.QueryAsync<UserAddress>(new CommandDefinition(sql, new { userId }, tx, cancellationToken: cancellationToken));
        return items.ToList();
    }

    public async Task<UserAddress?> GetDefaultByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var sql = SelectSql + " WHERE user_id = @userId ORDER BY is_default DESC, created_at DESC LIMIT 1";
        return await conn.QuerySingleOrDefaultAsync<UserAddress>(new CommandDefinition(sql, new { userId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<UserAddress> InsertAsync(UserAddress address, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO user_addresses (address_id, user_id, address_line1, address_line2, city, state, country, postal_code, latitude, longitude, is_default, created_at, updated_at)
            VALUES (@AddressId, @UserId, @AddressLine1, @AddressLine2, @City, @State, @Country, @PostalCode, @Latitude, @Longitude, @IsDefault, @CreatedAt, @UpdatedAt)
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, address, tx, cancellationToken: cancellationToken));
        return address;
    }

    public async Task UpdateAsync(UserAddress address, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE user_addresses SET
                address_line1 = @AddressLine1,
                address_line2 = @AddressLine2,
                city = @City,
                state = @State,
                country = @Country,
                postal_code = @PostalCode,
                latitude = @Latitude,
                longitude = @Longitude,
                is_default = @IsDefault,
                updated_at = @UpdatedAt
            WHERE address_id = @AddressId
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, address, tx, cancellationToken: cancellationToken));
    }

    public async Task ClearDefaultAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = "UPDATE user_addresses SET is_default = FALSE, updated_at = NOW() WHERE user_id = @userId";
        await conn.ExecuteAsync(new CommandDefinition(sql, new { userId }, tx, cancellationToken: cancellationToken));
    }

    public async Task DeleteAsync(Guid addressId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        await conn.ExecuteAsync(new CommandDefinition("DELETE FROM user_addresses WHERE address_id = @addressId", new { addressId }, tx, cancellationToken: cancellationToken));
    }
}
