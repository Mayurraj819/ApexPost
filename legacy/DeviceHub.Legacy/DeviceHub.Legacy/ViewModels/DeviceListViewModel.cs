using System.Collections.ObjectModel;
using System.Windows.Input;
using DeviceHub.Legacy.Models;
using DeviceHub.Legacy.Services;
using DeviceHub.Legacy.Views;
using Xamarin.Forms;

namespace DeviceHub.Legacy.ViewModels
{
    public class DeviceListViewModel : BaseViewModel
    {
        public const string DeviceAddedMessage = "DeviceAdded";

        private readonly IDeviceStore _store;
        private readonly IPlatformInfoService _platformInfo;
        private string _footerText = string.Empty;

        public ObservableCollection<DeviceItem> Devices { get; } = new ObservableCollection<DeviceItem>();

        public ICommand RefreshCommand { get; }
        public ICommand AddDeviceCommand { get; }
        public ICommand ShowDetailsCommand { get; }

        public string FooterText
        {
            get => _footerText;
            set => SetProperty(ref _footerText, value);
        }

        public DeviceListViewModel()
        {
            Title = "Devices";

            // MIGRATION POINT: DependencyService.Get<T>() (service locator -> constructor injection)
            _store = DependencyService.Get<IDeviceStore>();
            _platformInfo = DependencyService.Get<IPlatformInfoService>();

            RefreshCommand = new Command(LoadDevices);
            AddDeviceCommand = new Command(async () =>
                await Application.Current.MainPage.Navigation.PushAsync(new AddDevicePage()));
            ShowDetailsCommand = new Command<DeviceItem>(async device =>
            {
                if (device == null) return;
                await Application.Current.MainPage.DisplayAlert(   // MIGRATION POINT: DisplayAlert -> DisplayAlertAsync
                    device.AssetTag,
                    $"{device.Name}\nSite: {device.Site}\nStatus: {device.Status}\nBattery: {device.BatteryPercent}%",
                    "OK");
            });

            // MIGRATION POINT: MessagingCenter (internal in .NET 10 -> WeakReferenceMessenger)
            MessagingCenter.Subscribe<AddDeviceViewModel, DeviceItem>(this, DeviceAddedMessage, (sender, device) =>
            {
                // MIGRATION POINT: Device.BeginInvokeOnMainThread -> MainThread / Dispatcher
                Device.BeginInvokeOnMainThread(() => Devices.Add(device));
            });

            LoadDevices();
            BuildFooter();
        }

        private void LoadDevices()
        {
            IsBusy = true;
            Devices.Clear();
            foreach (var device in _store.GetAll())
                Devices.Add(device);
            IsBusy = false;
        }

        private void BuildFooter()
        {
            int launches = 0;
            if (Application.Current.Properties.ContainsKey("LaunchCount"))
                launches = (int)Application.Current.Properties["LaunchCount"];

            // MIGRATION POINT: Device.RuntimePlatform -> DeviceInfo.Platform
            var model = _platformInfo?.GetDeviceModel() ?? "unknown device";
            var os = _platformInfo?.GetOsVersion() ?? "?";
            FooterText = $"{Device.RuntimePlatform} {os} · {model} · launches: {launches}";
        }
    }
}
