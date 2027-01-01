using System.Collections.ObjectModel;
using ApexPost.Courier.Migrated.Models;
using ApexPost.Courier.Migrated.Services;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Courier.Migrated.ViewModels;

public sealed partial class DeliveryListViewModel : BaseViewModel
{
    private readonly IDeliveryStore store;
    private readonly INavigationService navigation;
    private readonly IMessenger messenger;
    private readonly IUiDispatcher dispatcher;
    private bool subscribed;
    private string summary = "";
    public ObservableCollection<Delivery> Deliveries { get; } = [];
    public string Summary { get => summary; private set => SetProperty(ref summary, value); }

    public DeliveryListViewModel(IDeliveryStore store, INavigationService navigation, IMessenger messenger, IUiDispatcher dispatcher)
    {
        this.store = store; this.navigation = navigation; this.messenger = messenger; this.dispatcher = dispatcher;
        Title = "Today's deliveries";
    }

    public void Activate()
    {
        if (!subscribed)
        {
            messenger.Register<DeliveryChangedMessage>(this, static (recipient, _) =>
            {
                var self = (DeliveryListViewModel)recipient;
                self.dispatcher.Dispatch(self.Refresh);
            });
            subscribed = true;
        }
        Refresh();
    }

    public void Deactivate()
    {
        if (subscribed) messenger.Unregister<DeliveryChangedMessage>(this);
        subscribed = false;
    }

    [RelayCommand]
    public void Refresh()
    {
        IsBusy = true;
        try
        {
            Deliveries.Clear();
            foreach (var row in store.GetAll()) Deliveries.Add(row);
            Summary = $"{Deliveries.Count(x => x.IsDelivered)} delivered / {Deliveries.Count} total";
        }
        finally { IsBusy = false; }
    }
    public Task OpenAsync(Delivery delivery) => navigation.GoAsync("delivery-details", delivery.TrackingNumber);
}
