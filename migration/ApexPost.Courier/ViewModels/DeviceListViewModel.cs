using System.Collections.ObjectModel;
using ApexPost.Courier.Migrated.Models;
using ApexPost.Courier.Migrated.Services;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Courier.Migrated.ViewModels;

public sealed partial class DeviceListViewModel : BaseViewModel
{
    private readonly IDeviceStore store;
    private readonly IDeviceInfoService platform;
    private readonly IAppSettings settings;
    private readonly INavigationService navigation;
    private readonly IMessenger messenger;
    private readonly IUiDispatcher dispatcher;
    private bool subscribed;
    private string footerText = "";
    public ObservableCollection<DeviceItem> Devices { get; } = [];
    public string FooterText { get => footerText; private set => SetProperty(ref footerText, value); }

    public DeviceListViewModel(IDeviceStore store, IDeviceInfoService platform, IAppSettings settings,
        INavigationService navigation, IMessenger messenger, IUiDispatcher dispatcher)
    {
        this.store = store; this.platform = platform; this.settings = settings;
        this.navigation = navigation; this.messenger = messenger; this.dispatcher = dispatcher;
        Title = "Company devices";
    }

    public void Activate()
    {
        if (!subscribed)
        {
            messenger.Register<DeviceAddedMessage>(this, static (recipient, _) =>
            {
                var self = (DeviceListViewModel)recipient;
                self.dispatcher.Dispatch(self.Refresh);
            });
            subscribed = true;
        }
        Refresh();
        FooterText = $"{platform.GetPlatform()} {platform.GetOsVersion()} · {platform.GetDeviceModel()} · launches: {settings.LaunchCount}";
    }

    public void Deactivate()
    {
        if (subscribed) messenger.Unregister<DeviceAddedMessage>(this);
        subscribed = false;
    }

    [RelayCommand]
    public void Refresh()
    {
        IsBusy = true;
        try { Devices.Clear(); foreach (var device in store.GetAll()) Devices.Add(device); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private Task AddDeviceAsync() => navigation.GoAsync("add-device");
    public Task ShowDetailsAsync(DeviceItem device) => navigation.AlertAsync(device.AssetTag,
        $"{device.Name}\nSite: {device.Site}\nStatus: {device.Status}\nBattery: {device.BatteryPercent}%");
}
