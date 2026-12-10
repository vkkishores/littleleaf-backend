using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : RepositoryBase, IUserRepository
{
    public UserRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    private const string SelectSql = """
        SELECT user_id AS UserId, first_name AS FirstName, last_name AS LastName, email AS Email,
               mobile_number AS MobileNumber, google_subject AS GoogleSubject, profile_image_url AS ProfileImageUrl,
               community_id AS CommunityId, whatsapp_notifications_enabled AS WhatsappNotificationsEnabled,
               role AS Role, account_status AS AccountStatus,
               created_at AS CreatedAt, updated_at AS UpdatedAt
        FROM users
        """;

    public async Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<User>(new CommandDefinition(
            SelectSql + " WHERE user_id = @userId", new { userId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<User>(new CommandDefinition(
            SelectSql + " WHERE LOWER(email) = LOWER(@email)", new { email }, tx, cancellationToken: cancellationToken));
    }

    public async Task<User?> GetByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<User>(new CommandDefinition(
            SelectSql + " WHERE google_subject = @googleSubject", new { googleSubject }, tx, cancellationToken: cancellationToken));
    }

    public async Task<User> InsertAsync(User user, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO users (
                user_id, first_name, last_name, email, mobile_number, google_subject, profile_image_url,
                community_id, whatsapp_notifications_enabled, role, account_status, created_at, updated_at)
            VALUES (
                @UserId, @FirstName, @LastName, @Email, @MobileNumber, @GoogleSubject, @ProfileImageUrl,
                @CommunityId, @WhatsappNotificationsEnabled, @Role, @AccountStatus, @CreatedAt, @UpdatedAt)
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, user, tx, cancellationToken: cancellationToken));
        return user;
    }

    public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE users SET
                first_name = @FirstName,
                last_name = @LastName,
                email = @Email,
                mobile_number = @MobileNumber,
                google_subject = @GoogleSubject,
                profile_image_url = @ProfileImageUrl,
                community_id = @CommunityId,
                whatsapp_notifications_enabled = @WhatsappNotificationsEnabled,
                role = @Role,
                account_status = @AccountStatus,
                updated_at = @UpdatedAt
            WHERE user_id = @UserId
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, user, tx, cancellationToken: cancellationToken));
    }
}
