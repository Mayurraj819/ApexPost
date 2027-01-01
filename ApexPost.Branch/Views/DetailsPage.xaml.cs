namespace ApexPost.Branch;
public partial class DetailsPage : ContentPage
{
    private IDisposable? shipmentListener, intakeListener;
    public DetailsModel Model { get; }
    public DetailsPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        shipmentListener ??= App.Offline.WatchShipments(Model.ReloadCached);
        intakeListener ??= App.Offline.WatchIntakes(Model.ReloadCached);
    }
    protected override void OnDisappearing()
    {
        shipmentListener?.Dispose(); shipmentListener = null;
        intakeListener?.Dispose(); intakeListener = null;
        base.OnDisappearing();
    }
}
