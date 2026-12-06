using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : RepositoryBase, IUserRepository
{
    public UserRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    public async Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            SELECT user_id AS UserId, first_name AS FirstName, last_name AS LastName, email AS Email,
                   mobile_number AS MobileNumber, google_subject AS GoogleSubject, profile_image_url AS ProfileImageUrl,
                   role AS Role, account_status AS AccountStatus, created_at AS CreatedAt, updated_at AS UpdatedAt
            FROM users WHERE user_id = @userId
            """;
        return await conn.QuerySingleOrDefaultAsync<User>(new CommandDefinition(sql, new { userId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            SELECT user_id AS UserId, first_name AS FirstName, last_name AS LastName, email AS Email,
                   mobile_number AS MobileNumber, google_subject AS GoogleSubject, profile_image_url AS ProfileImageUrl,
                   role AS Role, account_status AS AccountStatus, created_at AS CreatedAt, updated_at AS UpdatedAt
            FROM users WHERE LOWER(email) = LOWER(@email)
            """;
        return await conn.QuerySingleOrDefaultAsync<User>(new CommandDefinition(sql, new { email }, tx, cancellationToken: cancellationToken));
    }

    public async Task<User?> GetByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            SELECT user_id AS UserId, first_name AS FirstName, last_name AS LastName, email AS Email,
                   mobile_number AS MobileNumber, google_subject AS GoogleSubject, profile_image_url AS ProfileImageUrl,
                   role AS Role, account_status AS AccountStatus, created_at AS CreatedAt, updated_at AS UpdatedAt
            FROM users WHERE google_subject = @googleSubject
            """;
        return await conn.QuerySingleOrDefaultAsync<User>(new CommandDefinition(sql, new { googleSubject }, tx, cancellationToken: cancellationToken));
    }

    public async Task<User> InsertAsync(User user, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO users (user_id, first_name, last_name, email, mobile_number, google_subject, profile_image_url, role, account_status, created_at, updated_at)
            VALUES (@UserId, @FirstName, @LastName, @Email, @MobileNumber, @GoogleSubject, @ProfileImageUrl, @Role, @AccountStatus, @CreatedAt, @UpdatedAt)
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
                mobile_number = @MobileNumber,
                google_subject = @GoogleSubject,
                profile_image_url = @ProfileImageUrl,
                role = @Role,
                account_status = @AccountStatus,
                updated_at = @UpdatedAt
            WHERE user_id = @UserId
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, user, tx, cancellationToken: cancellationToken));
    }
}
