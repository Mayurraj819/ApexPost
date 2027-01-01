using ApexPost.Courier.Migrated.Models;
using ApexPost.Courier.Migrated.Services;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Courier.Migrated.ViewModels;

public sealed partial class DeliveryDetailsViewModel : BaseViewModel
{
    private readonly IDeliveryStore store;
    private readonly IToastService toast;
    private readonly IFileShareService share;
    private readonly IMessenger messenger;
    private Delivery? delivery;
    public Delivery? Delivery { get => delivery; private set { if (SetProperty(ref delivery, value)) { MarkDeliveredCommand.NotifyCanExecuteChanged(); ShareSummaryCommand.NotifyCanExecuteChanged(); } } }

    public DeliveryDetailsViewModel(IDeliveryStore store, IToastService toast, IFileShareService share, IMessenger messenger)
    {
        this.store = store; this.toast = toast; this.share = share; this.messenger = messenger;
        Title = "Delivery details";
    }

    public void Load(string trackingNumber) => Delivery = store.Get(trackingNumber);
    private bool CanMarkDelivered() => Delivery is { IsDelivered: false };
    private bool HasDelivery() => Delivery is not null;

    [RelayCommand(CanExecute = nameof(CanMarkDelivered))]
    public async Task MarkDeliveredAsync()
    {
        if (Delivery is not { IsDelivered: false } row) return;
        Delivery = store.MarkDelivered(row.TrackingNumber);
        messenger.Send(new DeliveryChangedMessage(row.TrackingNumber));
        await toast.ShowAsync("Delivery marked as delivered");
    }

    [RelayCommand(CanExecute = nameof(HasDelivery))]
    public Task ShareSummaryAsync() => Delivery is { } row
        ? share.ShareSummaryAsync($"{row.TrackingNumber}\nRecipient: {row.Recipient}\nRoute: {row.Route}\nStatus: {row.Status}")
        : Task.CompletedTask;
}
