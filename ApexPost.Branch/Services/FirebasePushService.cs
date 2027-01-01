#if ANDROID && FIREBASE_CONFIGURED
using Android.App;
using Android.Content;
using Android.OS;
using Plugin.Firebase.CloudMessaging;
using Plugin.Firebase.CloudMessaging.EventArgs;
using Microsoft.Maui.ApplicationModel;
#endif

namespace ApexPost.Branch;

// Firebase is an Android-only app concern. Windows still uses NotificationService.
public sealed class FirebasePushService : IDisposable
{
#if ANDROID && FIREBASE_CONFIGURED
    private readonly NotificationService notifications;
#endif
    public FirebasePushService(NotificationService notifications)
    {
#if ANDROID && FIREBASE_CONFIGURED
        this.notifications = notifications;
#else
        ArgumentNullException.ThrowIfNull(notifications);
#endif
    }
    private const string TokenKey = "week10.fcm";
    private const string AlertsKey = "week10.alerts";
    private const string TopicKey = "week10.topic";
    private const string BranchKey = "week10.branch-code";
#if ANDROID && FIREBASE_CONFIGURED
    private bool ready;
#endif
    private bool pendingTap;
    private string? pendingTracking = null;
    public event Action? StateChanged;
    public bool Supported =>
#if ANDROID && FIREBASE_CONFIGURED
        true;
#else
        false;
#endif
    public string Explanation =>
#if ANDROID && FIREBASE_CONFIGURED
        "Firebase messages are sent from the Firebase Console.";
#elif ANDROID
        "Add your own google-services.json and rebuild to enable Firebase alerts.";
#else
        "Firebase messages are available on Android only.";
#endif
    public bool AlertsEnabled => Preferences.Default.Get(AlertsKey, false);
    public bool TopicEnabled => Preferences.Default.Get(TopicKey, false);
    public string BranchCode
    {
        get => Preferences.Default.Get(BranchKey, "PUNE");
        set => Preferences.Default.Set(BranchKey, value.Trim().ToUpperInvariant());
    }
    private string Topic => $"branch-{BranchCode}";

#if ANDROID
    public void PlatformReady(Android.App.Activity activity)
    {
#if FIREBASE_CONFIGURED
        if (ready) return;
        ready = true;
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            var manager = (NotificationManager)activity.GetSystemService(Context.NotificationService)!;
            manager.CreateNotificationChannel(new NotificationChannel("shipment_updates", "Shipment updates", NotificationImportance.High));
            manager.CreateNotificationChannel(new NotificationChannel("branch_announcements", "Branch announcements", NotificationImportance.Default));
            FirebaseCloudMessagingImplementation.ChannelId = "branch_announcements";
        }
        var messaging = CrossFirebaseCloudMessaging.Current;
        // Console notification+data is displayed by Android in the background.
        // Suppress the plugin's additional local display for foreground callbacks.
        FirebaseCloudMessagingImplementation.ShowLocalNotificationAction = _ => { };
        messaging.NotificationReceived += Received;
        messaging.NotificationTapped += Tapped;
        messaging.TokenChanged += TokenChanged;
        if (AlertsEnabled) _ = RefreshAfterStartupAsync();
#endif
    }
#endif

    public async Task<string> TokenSuffixAsync()
    {
        try
        {
            var token = await SecureStorage.Default.GetAsync(TokenKey);
            return string.IsNullOrEmpty(token) ? "Not registered" : token[^Math.Min(6, token.Length)..];
        }
        catch { return "Unavailable"; }
    }

    public async Task CopyTokenAsync()
    {
        try
        {
            var token = await SecureStorage.Default.GetAsync(TokenKey);
            if (string.IsNullOrWhiteSpace(token)) throw new DeviceOperationException("No token is available. Turn alerts on first.");
            await Clipboard.Default.SetTextAsync(token);
        }
        catch (DeviceOperationException) { throw; }
        catch { throw new DeviceOperationException("Cannot copy the token."); }
    }

    public async Task<bool> SetAlertsAsync(bool enabled)
    {
#if ANDROID && FIREBASE_CONFIGURED
        if (!ready) return false;
        if (enabled)
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                var status = await Permissions.CheckStatusAsync<PostNotificationPermission>();
                if (status != PermissionStatus.Granted)
                    status = await Permissions.RequestAsync<PostNotificationPermission>();
                if (status != PermissionStatus.Granted) return false;
            }
            await RefreshAsync();
            if (!TopicEnabled) await SetTopicAsync(true);
        }
        else if (TopicEnabled) await SetTopicAsync(false);
        Preferences.Default.Set(AlertsKey, enabled);
        StateChanged?.Invoke();
        return true;
#else
        await Task.CompletedTask;
        return false;
#endif
    }

    public async Task SetTopicAsync(bool enabled)
    {
#if ANDROID && FIREBASE_CONFIGURED
        if (!ready) throw new DeviceOperationException("Firebase is not initialized.");
        if (!System.Text.RegularExpressions.Regex.IsMatch(BranchCode, @"^[A-Z0-9_-]{1,30}$"))
            throw new DeviceOperationException("Enter a valid branch code.");
        if (enabled) await CrossFirebaseCloudMessaging.Current.SubscribeToTopicAsync(Topic);
        else await CrossFirebaseCloudMessaging.Current.UnsubscribeFromTopicAsync(Topic);
        Preferences.Default.Set(TopicKey, enabled);
        StateChanged?.Invoke();
#else
        await Task.CompletedTask;
#endif
    }

    private async Task RefreshAfterStartupAsync()
    {
        try { await RefreshAsync(); }
        catch (DeviceOperationException) { /* Settings shows registration status. */ }
    }

    public async Task RefreshAsync()
    {
#if ANDROID && FIREBASE_CONFIGURED
        if (!ready) return;
        try
        {
            await CrossFirebaseCloudMessaging.Current.CheckIfValidAsync();
            var token = await CrossFirebaseCloudMessaging.Current.GetTokenAsync();
            await SecureStorage.Default.SetAsync(TokenKey, token);
            if (AlertsEnabled && TopicEnabled)
                await CrossFirebaseCloudMessaging.Current.SubscribeToTopicAsync(Topic);
            MainThread.BeginInvokeOnMainThread(() => StateChanged?.Invoke());
        }
        catch { throw new DeviceOperationException("Firebase registration is unavailable. Check connectivity and local configuration."); }
#else
        await Task.CompletedTask;
        StateChanged?.Invoke();
#endif
    }

#if ANDROID && FIREBASE_CONFIGURED
    private async void TokenChanged(object? sender, FCMTokenChangedEventArgs args)
    {
        try
        {
            await SecureStorage.Default.SetAsync(TokenKey, args.Token);
            if (AlertsEnabled && TopicEnabled) await CrossFirebaseCloudMessaging.Current.SubscribeToTopicAsync(Topic);
            MainThread.BeginInvokeOnMainThread(() => StateChanged?.Invoke());
        }
        catch { /* never log token values */ }
    }
    private static string? Data(FCMNotification message, string key) =>
        message.Data is not null && message.Data.TryGetValue(key, out var value) ? value : null;
    private string? Store(FCMNotification message, bool banner)
    {
        var tracking = Data(message, "trackingNumber");
        var id = Data(message, "messageId") ?? Data(message, "google.message_id");
        notifications.Add(string.IsNullOrWhiteSpace(message.Title) ? "Branch alert" : message.Title,
            string.IsNullOrWhiteSpace(message.Body) ? "Open the notification for details." : message.Body,
            TrackingRules.IsValid(tracking) ? tracking : null, id is null ? null : "fcm-" + id, banner);
        return tracking;
    }
    private void Received(object? sender, FCMNotificationReceivedEventArgs args) => Store(args.Notification, AlertsEnabled);
    private void Tapped(object? sender, FCMNotificationTappedEventArgs args)
    {
        pendingTracking = Store(args.Notification, false);
        pendingTap = true;
        MainThread.BeginInvokeOnMainThread(async () => await DeliverPendingAsync());
    }
    private sealed class PostNotificationPermission : Permissions.BasePlatformPermission
    {
        public PostNotificationPermission() { }
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            OperatingSystem.IsAndroidVersionAtLeast(33)
                ? [(Android.Manifest.Permission.PostNotifications, true)]
                : [];
    }
#endif

    public async Task DeliverPendingAsync()
    {
        if (!pendingTap || Shell.Current is null || Shell.Current.CurrentPage is null) return;
        pendingTap = false;
        try { await NotificationService.OpenAsync(pendingTracking); }
        catch { pendingTap = true; }
    }

    public void Dispose()
    {
#if ANDROID && FIREBASE_CONFIGURED
        if (!ready) return;
        CrossFirebaseCloudMessaging.Current.NotificationReceived -= Received;
        CrossFirebaseCloudMessaging.Current.NotificationTapped -= Tapped;
        CrossFirebaseCloudMessaging.Current.TokenChanged -= TokenChanged;
#endif
    }
}
