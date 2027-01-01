namespace ApexPost.Branch;
public partial class NotificationsPage : ContentPage
{
    public NotificationsModel Model { get; }
    private IDisposable? listener;
    public NotificationsPage()
    {
        Model = new(App.Notifications);
        InitializeComponent();
        BindingContext = Model;
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        listener ??= App.Notifications.Watch(Model.Refresh);
        Model.Refresh();
    }
    protected override void OnDisappearing()
    {
        listener?.Dispose(); listener = null;
        base.OnDisappearing();
    }
}
