namespace ApexPost.Branch;

public sealed partial class NotificationsModel(NotificationService service) : ObservableObject
{
    public ObservableCollection<BranchNotification> Items { get; } = [];
    [ObservableProperty] public partial string Summary { get; set; } = "";
    public void Refresh()
    {
        Items.Clear();
        foreach (var item in service.Items) Items.Add(item);
        Summary = $"{service.Unread} unread · {Items.Count} saved";
    }
    [RelayCommand] private void MarkAllRead() => service.MarkAllRead();
    [RelayCommand] private async Task Clear()
    {
        if (await Shell.Current.DisplayAlertAsync("Clear notifications?", "Remove the saved notification list?", "Clear", "Cancel"))
            service.Clear();
    }
    [RelayCommand] private Task Open(BranchNotification item)
    {
        service.MarkRead(item.Id);
        return NotificationService.OpenAsync(item.TrackingNumber);
    }
}

public sealed partial class OutboxModel(OfflineShipmentDataService service) : ObservableObject
{
    public ObservableCollection<PendingChange> Items { get; } = [];
    [ObservableProperty] public partial string Summary { get; set; } = "";
    public void Refresh()
    {
        Items.Clear();
        foreach (var entry in service.Changes) Items.Add(entry);
        Summary = $"Waiting to send ({service.Waiting}) · {Items.Count(x => x.State == "Failed")} failed · {Items.Count(x => x.State == "Conflict")} conflicts";
    }
    [RelayCommand] private Task SendNow() => service.SendAsync();
    [RelayCommand] private Task KeepServer(PendingChange item) => service.ResolveAsync(item, true);
    [RelayCommand] private Task SendMine(PendingChange item) => service.ResolveAsync(item, false);
}
