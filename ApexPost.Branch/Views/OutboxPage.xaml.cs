namespace ApexPost.Branch;
public partial class OutboxPage : ContentPage
{
    public OutboxModel Model { get; }
    private IDisposable? listener;
    public OutboxPage()
    {
        Model = new(App.Offline);
        InitializeComponent();
        BindingContext = Model;
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        listener ??= App.Offline.WatchOutbox(Model.Refresh);
        Model.Refresh();
    }
    protected override void OnDisappearing()
    {
        listener?.Dispose(); listener = null;
        base.OnDisappearing();
    }
}
