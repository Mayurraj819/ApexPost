using System.Collections.Generic;
using System.Windows.Input;
using DeviceHub.Legacy.Models;
using DeviceHub.Legacy.Services;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace DeviceHub.Legacy.ViewModels
{
    public class AddDeviceViewModel : BaseViewModel
    {
        private readonly IDeviceStore _store;
        private string _assetTag = string.Empty;
        private string _name = string.Empty;
        private string _site = string.Empty;
        private string _status = "Active";
        private string _batteryText = "100";
        private string _errorMessage = string.Empty;

        public IList<string> Statuses { get; } = new List<string> { "Active", "Repair", "Retired" };

        public string AssetTag { get => _assetTag; set => SetProperty(ref _assetTag, value); }
        public string Name { get => _name; set => SetProperty(ref _name, value); }
        public string Site { get => _site; set => SetProperty(ref _site, value); }
        public string Status { get => _status; set => SetProperty(ref _status, value); }
        public string BatteryText { get => _batteryText; set => SetProperty(ref _batteryText, value); }
        public string ErrorMessage { get => _errorMessage; set => SetProperty(ref _errorMessage, value); }

        public ICommand SaveCommand { get; }

        public AddDeviceViewModel()
        {
            Title = "Add device";
            _store = DependencyService.Get<IDeviceStore>();          // MIGRATION POINT

            // MIGRATION POINT: Xamarin.Essentials.Preferences -> Microsoft.Maui.Storage.Preferences
            Site = Preferences.Get("LastSite", "North Warehouse");

            SaveCommand = new Command(async () => await SaveAsync());
        }

        private async System.Threading.Tasks.Task SaveAsync()
        {
            ErrorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(AssetTag) || string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Site))
            {
                ErrorMessage = "Asset tag, name and site are required.";
                return;
            }

            if (!int.TryParse(BatteryText, out var battery) || battery < 0 || battery > 100)
            {
                ErrorMessage = "Battery must be a number from 0 to 100.";
                return;
            }

            var device = new DeviceItem
            {
                AssetTag = AssetTag.Trim().ToUpperInvariant(),
                Name = Name.Trim(),
                Site = Site.Trim(),
                Status = Status,
                BatteryPercent = battery
            };

            _store.Add(device);
            Preferences.Set("LastSite", device.Site);

            // MIGRATION POINT: MessagingCenter.Send
            MessagingCenter.Send(this, DeviceListViewModel.DeviceAddedMessage, device);

            await Application.Current.MainPage.Navigation.PopAsync();
        }
    }
}
