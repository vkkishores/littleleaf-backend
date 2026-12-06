using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;
using LittleLeaf.Domain.Entities;
using LittleLeaf.Domain.Exceptions;

namespace LittleLeaf.Application.Notifications;

public sealed record NotificationDto(
    Guid NotificationId,
    Guid UserId,
    string Title,
    string Message,
    string NotificationType,
    Guid? ReferenceId,
    bool IsRead,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetMineAsync(CancellationToken cancellationToken = default);
    Task MarkReadAsync(Guid notificationId, CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(CancellationToken cancellationToken = default);
}

public sealed class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ICurrentUserService _currentUser;

    public NotificationService(INotificationRepository notificationRepository, ICurrentUserService currentUser)
    {
        _notificationRepository = notificationRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<NotificationDto>> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var items = await _notificationRepository.GetByUserIdAsync(_currentUser.GetRequiredUserId(), cancellationToken);
        return items.Select(ToDto).ToList();
    }

    public async Task MarkReadAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        var item = await _notificationRepository.GetByIdAsync(notificationId, cancellationToken)
                   ?? throw new NotFoundException("Notification not found.");
        if (item.UserId != _currentUser.GetRequiredUserId())
            throw new ForbiddenException("You cannot update this notification.");

        await _notificationRepository.MarkReadAsync(notificationId, cancellationToken);
    }

    public async Task MarkAllReadAsync(CancellationToken cancellationToken = default)
    {
        await _notificationRepository.MarkAllReadAsync(_currentUser.GetRequiredUserId(), cancellationToken);
    }

    private static NotificationDto ToDto(Notification n) => new(
        n.NotificationId,
        n.UserId,
        n.Title,
        n.Message,
        n.NotificationType,
        n.ReferenceId,
        n.IsRead,
        n.CreatedAt,
        n.ReadAt);
}
