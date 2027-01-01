using ApexPost.Courier.Migrated.Services;
using ApexPost.Courier.Migrated.ViewModels;
using ApexPost.Courier.Migrated.Views;
using CommunityToolkit.Maui;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace ApexPost.Courier.Migrated;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>().UseMauiCommunityToolkit();
        builder.Services.AddSingleton<IDeviceStore, DeviceStore>();
        builder.Services.AddSingleton<IDeliveryStore, DeliveryStore>();
        builder.Services.AddSingleton<IDeviceInfoService, DeviceInfoService>();
        builder.Services.AddSingleton<IPlatformInfoService>(sp => sp.GetRequiredService<IDeviceInfoService>());
        builder.Services.AddSingleton<IToastService, ToastService>();
        builder.Services.AddSingleton<IFileShareService, FileShareService>();
        builder.Services.AddSingleton<INavigationService, ShellNavigationService>();
        builder.Services.AddSingleton<IAppSettings, AppSettings>();
        builder.Services.AddSingleton<IUiDispatcher, MainThreadDispatcher>();
        builder.Services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);

        builder.Services.AddSingleton<DeliveryListViewModel>();
        builder.Services.AddSingleton<DeliveryListPage>();
        builder.Services.AddSingleton<DeviceListViewModel>();
        builder.Services.AddSingleton<DeviceListPage>();
        builder.Services.AddTransient<DeliveryDetailsViewModel>();
        builder.Services.AddTransient<DeliveryDetailsPage>();
        builder.Services.AddTransient<AddDeviceViewModel>();
        builder.Services.AddTransient<AddDevicePage>();
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddSingleton<Func<AppShell>>(sp => () => sp.GetRequiredService<AppShell>());
        return builder.Build();
    }
}
