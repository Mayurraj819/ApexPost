namespace ApexPost.Branch;
public partial class ShipmentsPage : ContentPage
{
    private IDisposable? shipments;
    private IDisposable? outbox;
    public ShipmentsModel Model { get; }
    public ShipmentsPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        shipments ??= App.Offline.WatchShipments(Model.ReloadCached);
        outbox ??= App.Offline.WatchOutbox(Model.RefreshOfflineStatus);
        Connectivity.Current.ConnectivityChanged += ConnectionChanged;
        Model.RefreshOfflineStatus();
    }
    private void ConnectionChanged(object? sender, ConnectivityChangedEventArgs e) => MainThread.BeginInvokeOnMainThread(Model.RefreshOfflineStatus);
    protected override void OnDisappearing()
    {
        shipments?.Dispose(); shipments = null;
        outbox?.Dispose(); outbox = null;
        Connectivity.Current.ConnectivityChanged -= ConnectionChanged;
        base.OnDisappearing();
    }
}
