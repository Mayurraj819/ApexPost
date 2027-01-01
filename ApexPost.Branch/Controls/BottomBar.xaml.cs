namespace ApexPost.Branch;
public partial class BottomBar : ContentView
{
    public static readonly BindableProperty ActiveRouteProperty=BindableProperty.Create(nameof(ActiveRoute),typeof(string),typeof(BottomBar),"");
    public string ActiveRoute { get=>(string)GetValue(ActiveRouteProperty); set=>SetValue(ActiveRouteProperty,value); }
    private bool navigating;
    private IDisposable? notificationListener;
    public BottomBar()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            notificationListener ??= App.Notifications.Watch(UpdateUnread);
            UpdateUnread();
        };
        Unloaded += (_, _) => { notificationListener?.Dispose(); notificationListener = null; };
    }
    private void UpdateUnread() => Alerts.Text = $"Alerts ({App.Notifications.Unread})";
    private async void NavigateClicked(object? sender,EventArgs e)
    {
        if(navigating || BindingContext is Screen { IsBusy:true } || sender is not Button { CommandParameter:string route } || route==ActiveRoute) return;
        navigating=true;
        try { await Shell.Current.GoToAsync(route.StartsWith("scanner",StringComparison.Ordinal)?route:"//"+route); }
        catch { await Shell.Current.DisplayAlertAsync("Navigation","Please try again.","OK"); }
        finally { navigating=false; }
    }
}
