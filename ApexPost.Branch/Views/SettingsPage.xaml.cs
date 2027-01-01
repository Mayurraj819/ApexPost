namespace ApexPost.Branch;
public partial class SettingsPage : ContentPage
{
    public SettingsModel Model { get; }
    private bool loading;
    public SettingsPage()
    {
        Model = new(App.Service);
        InitializeComponent();
        BindingContext = Model;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        App.Push.StateChanged += PushChanged;
        FirebaseControls.IsVisible = App.Push.Supported;
        FirebaseExplanation.Text = App.Push.Explanation;
        try { DeviceSuffix.Text = "••••••" + (await App.Tokens.DeviceIdAsync()).ToString("D")[^6..]; }
        catch (DeviceOperationException) { App.LogOut("Secure storage is unavailable. Sign in again."); }
        await RefreshSettings();
    }
    protected override void OnDisappearing()
    {
        App.Push.StateChanged -= PushChanged;
        base.OnDisappearing();
    }
    private void PushChanged() => MainThread.BeginInvokeOnMainThread(async () => await RefreshSettings());
    private async Task RefreshSettings()
    {
        loading = true;
        try
        {
            AlertsSwitch.IsToggled = App.Push.AlertsEnabled;
            TopicSwitch.IsToggled = App.Push.TopicEnabled;
            BranchCodeEntry.Text = App.Push.BranchCode;
            BranchCodeEntry.IsEnabled = !App.Push.TopicEnabled;
            TokenSuffix.Text = "FCM token: " + await App.Push.TokenSuffixAsync();
        }
        finally { loading = false; }
    }
    private async void AlertsToggled(object? sender, ToggledEventArgs e)
    {
        if (loading) return;
        try
        {
            if (!await App.Push.SetAlertsAsync(e.Value) && e.Value)
            {
                if (await DisplayAlertAsync("Allow notifications", "Android permission is needed for shipment and branch alerts. You can allow notifications in the app settings.", "Open settings", "Not now"))
                    AppInfo.Current.ShowSettingsUI();
            }
            FirebaseStatus.Text = App.Push.AlertsEnabled ? "Alerts enabled." : "Alerts off.";
        }
        catch (Exception) { FirebaseStatus.Text = "Unable to register. Check Firebase configuration and connectivity."; }
        await RefreshSettings();
    }
    private async void TopicToggled(object? sender, ToggledEventArgs e)
    {
        if (loading) return;
        try
        {
            if (e.Value && !App.Push.AlertsEnabled)
            {
                FirebaseStatus.Text = "Enable Firebase alerts first.";
                await RefreshSettings();
                return;
            }
            if (e.Value) App.Push.BranchCode = BranchCodeEntry.Text ?? "";
            await App.Push.SetTopicAsync(e.Value);
            FirebaseStatus.Text = e.Value ? $"Subscribed to branch-{App.Push.BranchCode}." : "Topic unsubscribed.";
        }
        catch { FirebaseStatus.Text = "Topic change failed. Check connectivity and the branch code."; }
        await RefreshSettings();
    }
    private void BranchCodeCompleted(object? sender, EventArgs e)
    {
        if (!App.Push.TopicEnabled) App.Push.BranchCode = BranchCodeEntry.Text ?? "";
    }
    private async void CopyToken(object? sender, EventArgs e)
    {
        try { await App.Push.CopyTokenAsync(); FirebaseStatus.Text = "Token copied. Paste only in Firebase Console; do not screenshot or share it."; }
        catch (DeviceOperationException ex) { FirebaseStatus.Text = ex.Message; }
    }
}
