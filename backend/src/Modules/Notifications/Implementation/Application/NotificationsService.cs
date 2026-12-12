using Hv.Notifications.Contracts;

namespace Hv.Notifications.Application;

public interface INotificationsStore : INotificationsFacade, INotificationDelivery;

public sealed class NotificationsService(INotificationsStore store) : INotificationsFacade
{
    public Task<NotificationPage> ListOwnAsync(Guid userId, int page, int pageSize, bool? unread, CancellationToken ct) => store.ListOwnAsync(userId, page, pageSize, unread, ct);
    public Task<NotificationView?> MarkOwnReadAsync(Guid userId, Guid id, CancellationToken ct) => store.MarkOwnReadAsync(userId, id, ct);
}
