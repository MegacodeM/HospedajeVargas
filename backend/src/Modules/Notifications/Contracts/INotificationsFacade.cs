namespace Hv.Notifications.Contracts;

public sealed record NotificationView(Guid Id, string Kind, string Message, Guid ResourceId, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);
public sealed record NotificationPage(IReadOnlyList<NotificationView> Items, int Page, int PageSize, long Total);
public interface INotificationsFacade
{
    Task<NotificationPage> ListOwnAsync(Guid userId, int page, int pageSize, bool? unread, CancellationToken ct);
    Task<NotificationView?> MarkOwnReadAsync(Guid userId, Guid id, CancellationToken ct);
}
public interface INotificationDelivery
{
    Task ConsumeAsync(Guid eventId, Guid resourceId, string kind, string message, IReadOnlyCollection<Guid> recipients, CancellationToken ct);
}
