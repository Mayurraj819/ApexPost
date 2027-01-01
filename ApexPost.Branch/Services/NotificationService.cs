namespace ApexPost.Branch;

public sealed class NotificationService(IBranchRepository repository)
{
    public event Action<BranchNotification>? Banner;

    public IReadOnlyList<BranchNotification> Items => repository.Notifications();
    public int Unread => Items.Count(x => !x.Read);
    public IDisposable Watch(Action changed) => repository.WatchNotifications(changed);
    public void MarkRead(string id) => repository.MarkNotificationRead(id);
    public void MarkAllRead() => repository.MarkNotificationsRead();
    public void Clear() => repository.ClearNotifications();

    public void Add(string title, string body, string? tracking = null, string? id = null, bool showBanner = true)
    {
        var item = new BranchNotification(id ?? Guid.NewGuid().ToString("D"), title, body, tracking, DateTimeOffset.UtcNow);
        if (Items.Any(x => x.Id == item.Id)) return;
        repository.SaveNotification(item);
        if (showBanner) MainThread.BeginInvokeOnMainThread(() => Banner?.Invoke(item));
    }

    public static Task OpenAsync(string? tracking) => Shell.Current is null ? Task.CompletedTask :
        TrackingRules.IsValid(tracking)
            ? Shell.Current.GoToAsync(Routes.WithTracking("shipment-details", tracking!))
            : Shell.Current.GoToAsync("//notifications");
}
