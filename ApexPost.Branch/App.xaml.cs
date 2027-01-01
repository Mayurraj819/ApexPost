namespace ApexPost.Branch;
public partial class App : Application
{
    internal static IShipmentDataService Service { get; private set; } = null!;
    internal static OfflineShipmentDataService Offline { get; private set; } = null!;
    internal static NotificationService Notifications { get; private set; } = null!;
    internal static FirebasePushService Push { get; private set; } = null!;
    internal static TokenStorageService Tokens { get; private set; } = null!;
    private readonly CouchbaseDatabase database;
    private bool restored;
    private Button? banner;
    private CancellationTokenSource? bannerTimer;
    private static Window root = null!;
    public static int Generation { get; private set; }
    public static string ThemeMode => Preferences.Default.Get("theme-mode","System");
    public App(OfflineShipmentDataService service, NotificationService notifications, TokenStorageService tokens, CouchbaseDatabase database, FirebasePushService push)
    {
        this.database = database;
        Service = Offline = service;
        Notifications = notifications;
        Tokens = tokens;
        Push = push;
        notifications.Banner += ShowBanner;
        InitializeComponent();
        RequestedThemeChanged += (_,_)=>ApplyPalette();
        Theme(ThemeMode);
    }
    protected override Window CreateWindow(IActivationState? activationState)
    {
        root = new Window(new LoginPage());
        root.Created += async (_, _) =>
        {
            if (restored) return;
            restored = true;
            var session = await Tokens.ReadAsync(allowExpired: !Offline.Online);
            if (session is not null) Enter($"{session.Username} · {session.Role}");
            try { await Tokens.DeviceIdAsync(); } catch (DeviceOperationException) { LogOut("Secure storage is unavailable. Sign in again."); }
            Offline.Start();
        };
        root.Resumed += (_, _) => _ = Offline.SendAsync();
        root.Destroying += (_, _) =>
        {
            bannerTimer?.Cancel();
            restored = false;
#if WINDOWS
            Shutdown();
#endif
            // On Android a destroyed Activity isn't necessarily a process shutdown.
            // Keep the singleton alive for a recreated Window; OS releases it at process death.
        };
        return root;
    }

    internal void Shutdown()
    {
        Notifications.Banner -= ShowBanner;
        Push.Dispose();
        Offline.Dispose();
        database.Dispose();
    }

    // Global in-app banner, including Windows. It is attached to the currently
    // visible content page, never the OS notification scheduler.
    private async void ShowBanner(BranchNotification item)
    {
        if (Shell.Current?.CurrentPage is not ContentPage page || page.Content is not View content) return;
        bannerTimer?.Cancel();
        if (banner?.Parent is Grid previous) previous.Children.Remove(banner);
        Grid overlay;
        if (content is Grid { AutomationId: "week10-banner-overlay" } existing) overlay = existing;
        else
        {
            overlay = new Grid { AutomationId = "week10-banner-overlay" };
            page.Content = null;
            overlay.Children.Add(content);
            page.Content = overlay;
        }
        var button = new Button
        {
            Text = $"{item.Title} — {item.Body}", BackgroundColor = Color.FromArgb("#075C52"),
            TextColor = Colors.White, Margin = new Thickness(8, 4), VerticalOptions = LayoutOptions.Start,
            HorizontalOptions = LayoutOptions.Fill, ZIndex = 100
        };
        button.Clicked += async (_, _) =>
        {
            try { Notifications.MarkRead(item.Id); await NotificationService.OpenAsync(item.TrackingNumber); }
            catch { /* page may have been closed */ }
        };
        overlay.Children.Add(button);
        banner = button;
        bannerTimer = new CancellationTokenSource();
        try { await Task.Delay(TimeSpan.FromSeconds(4), bannerTimer.Token); }
        catch (OperationCanceledException) { }
        finally
        {
            if (button.Parent is Grid g) g.Children.Remove(button);
            if (ReferenceEquals(banner, button)) banner = null;
        }
    }
    public static void Enter(string user)
    {
        var shell = new AppShell(user);
        shell.Loaded += async (_, _) => await Push.DeliverPendingAsync();
        shell.Navigated += async (_, _) => await Push.DeliverPendingAsync();
        root.Page = shell;
    }
    public static void LogOut(string message)
    {
        Generation++; Service.Clear(); root.Page = new LoginPage(message);
    }
    public static void Theme(string mode)
    {
        if (mode is not ("Light" or "Dark" or "System")) mode = "System";
        Preferences.Default.Set("theme-mode", mode);
        Current!.UserAppTheme = mode switch { "Dark"=>AppTheme.Dark,"Light"=>AppTheme.Light,_=>AppTheme.Unspecified };
        ((App)Current).ApplyPalette();
    }
    private void ApplyPalette()
    {
        var dark = (UserAppTheme == AppTheme.Unspecified ? RequestedTheme : UserAppTheme) == AppTheme.Dark;
        ResourceDictionary palette = dark ? new DarkTheme() : new LightTheme();
        foreach(var key in palette.Keys) Resources[key]=palette[key];
    }
}
