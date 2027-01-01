namespace ApexPost.Courier.Migrated.Services;

public interface IToastService { Task ShowAsync(string message); }
public interface IDeviceInfoService : IPlatformInfoService { string GetPlatform(); }
public interface IFileShareService { Task ShareSummaryAsync(string summary); }

public interface INavigationService
{
    Task GoAsync(string route, string? trackingNumber = null);
    Task BackAsync();
    Task AlertAsync(string title, string message);
}
public interface IAppSettings
{
    int LaunchCount { get; }
    string LastSite { get; set; }
    void RecordLaunch();
}
public interface IUiDispatcher { void Dispatch(Action action); }
