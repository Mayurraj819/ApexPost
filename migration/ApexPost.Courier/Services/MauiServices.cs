using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;

namespace ApexPost.Courier.Migrated.Services;

// Android and Windows each compile the same MAUI-backed platform service implementations.
#if ANDROID || WINDOWS
public sealed class ToastService : IToastService
{
    public Task ShowAsync(string message) => Toast.Make(message, ToastDuration.Short).Show();
}

public sealed class FileShareService : IFileShareService
{
    public Task ShareSummaryAsync(string summary) => Share.Default.RequestAsync(
        new ShareTextRequest { Title = "Delivery summary", Text = summary });
}

public sealed class DeviceInfoService : IDeviceInfoService
{
    public string GetDeviceModel() => $"{DeviceInfo.Current.Manufacturer} {DeviceInfo.Current.Model}";
    public string GetOsVersion() => DeviceInfo.Current.VersionString;
    public string GetPlatform() => DeviceInfo.Current.Platform.ToString();
}

#endif

public sealed class ShellNavigationService : INavigationService
{
    public Task GoAsync(string route, string? trackingNumber = null) =>
        trackingNumber is null ? Shell.Current.GoToAsync(route)
        : Shell.Current.GoToAsync(route, new ShellNavigationQueryParameters { ["trackingNumber"] = trackingNumber });
    public Task BackAsync() => Shell.Current.GoToAsync("..");
    public Task AlertAsync(string title, string message) => Shell.Current.CurrentPage.DisplayAlertAsync(title, message, "OK");
}

public sealed class AppSettings : IAppSettings
{
    public int LaunchCount => Preferences.Default.Get("LaunchCount", 0);
    public string LastSite { get => Preferences.Default.Get("LastSite", "North Warehouse"); set => Preferences.Default.Set("LastSite", value); }
    public void RecordLaunch() => Preferences.Default.Set("LaunchCount", LaunchCount + 1);
}

public sealed class MainThreadDispatcher : IUiDispatcher
{
    public void Dispatch(Action action) => MainThread.BeginInvokeOnMainThread(action);
}
