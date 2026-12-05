namespace XYZEvents.Application.Interfaces;

public interface INotificationService
{
    Task NotifyEventCancelledAsync(
        Guid eventId,
        string eventTitle,
        CancellationToken cancellationToken = default);

    Task<int> SendEventRemindersAsync(
        Guid eventId,
        Guid currentUserId,
        bool isSuperAdmin,
        CancellationToken cancellationToken = default);
}
