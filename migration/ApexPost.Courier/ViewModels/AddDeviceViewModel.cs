using ApexPost.Courier.Migrated.Models;
using ApexPost.Courier.Migrated.Services;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Courier.Migrated.ViewModels;

public sealed partial class AddDeviceViewModel : BaseViewModel
{
    private readonly IDeviceStore store;
    private readonly IAppSettings settings;
    private readonly INavigationService navigation;
    private readonly IMessenger messenger;
    private string assetTag = "", name = "", site = "", status = "Active", batteryText = "100", errorMessage = "";
    public IList<string> Statuses { get; } = ["Active", "Repair", "Retired"];
    public string AssetTag { get => assetTag; set => SetProperty(ref assetTag, value); }
    public string Name { get => name; set => SetProperty(ref name, value); }
    public string Site { get => site; set => SetProperty(ref site, value); }
    public string Status { get => status; set => SetProperty(ref status, value); }
    public string BatteryText { get => batteryText; set => SetProperty(ref batteryText, value); }
    public string ErrorMessage { get => errorMessage; private set => SetProperty(ref errorMessage, value); }

    public AddDeviceViewModel(IDeviceStore store, IAppSettings settings, INavigationService navigation, IMessenger messenger)
    {
        this.store = store; this.settings = settings; this.navigation = navigation; this.messenger = messenger;
        Title = "Add device"; Site = settings.LastSite;
    }

    [RelayCommand]
    public async Task SaveAsync()
    {
        ErrorMessage = "";
        if (string.IsNullOrWhiteSpace(AssetTag) || string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Site))
        { ErrorMessage = "Asset tag, name and site are required."; return; }
        if (!int.TryParse(BatteryText, out int battery) || battery is < 0 or > 100)
        { ErrorMessage = "Battery must be a number from 0 to 100."; return; }
        if (!Statuses.Contains(Status)) { ErrorMessage = "Choose a status."; return; }
        var device = new DeviceItem { AssetTag = AssetTag.Trim().ToUpperInvariant(), Name = Name.Trim(), Site = Site.Trim(), Status = Status, BatteryPercent = battery };
        store.Add(device);
        settings.LastSite = device.Site;
        messenger.Send(new DeviceAddedMessage(device));
        await navigation.BackAsync();
    }
}
