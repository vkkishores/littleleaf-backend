using Dapper;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Infrastructure.Persistence.Repositories;

public sealed class NotificationRepository : RepositoryBase, INotificationRepository
{
    public NotificationRepository(IUnitOfWork unitOfWork) : base(unitOfWork) { }

    private const string SelectSql = """
        SELECT notification_id AS NotificationId, user_id AS UserId, title AS Title, message AS Message,
               notification_type AS NotificationType, reference_id AS ReferenceId, is_read AS IsRead,
               created_at AS CreatedAt, read_at AS ReadAt
        FROM notifications
        """;

    public async Task<IReadOnlyList<Notification>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        var items = await conn.QueryAsync<Notification>(new CommandDefinition(
            SelectSql + " WHERE user_id = @userId ORDER BY created_at DESC",
            new { userId }, tx, cancellationToken: cancellationToken));
        return items.ToList();
    }

    public async Task<Notification?> GetByIdAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        return await conn.QuerySingleOrDefaultAsync<Notification>(new CommandDefinition(
            SelectSql + " WHERE notification_id = @notificationId",
            new { notificationId }, tx, cancellationToken: cancellationToken));
    }

    public async Task<Notification> InsertAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            INSERT INTO notifications (notification_id, user_id, title, message, notification_type, reference_id, is_read, created_at, read_at)
            VALUES (@NotificationId, @UserId, @Title, @Message, @NotificationType, @ReferenceId, @IsRead, @CreatedAt, @ReadAt)
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, notification, tx, cancellationToken: cancellationToken));
        return notification;
    }

    public async Task MarkReadAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE notifications SET is_read = TRUE, read_at = NOW()
            WHERE notification_id = @notificationId
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, new { notificationId }, tx, cancellationToken: cancellationToken));
    }

    public async Task MarkAllReadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var (conn, tx) = await GetConnectionAsync(cancellationToken);
        const string sql = """
            UPDATE notifications SET is_read = TRUE, read_at = NOW()
            WHERE user_id = @userId AND is_read = FALSE
            """;
        await conn.ExecuteAsync(new CommandDefinition(sql, new { userId }, tx, cancellationToken: cancellationToken));
    }
}
