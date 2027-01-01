using ApexPost.Courier.Migrated.Models;
using ApexPost.Courier.Migrated.Services;
using ApexPost.Courier.Migrated.ViewModels;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Courier.Migration.Tests;

public sealed class MigrationTests
{
    [Fact]
    public void Embedded_six_deliveries_are_unique_and_initially_waiting()
    {
        var store = new DeliveryStore();
        Assert.Equal(6, store.GetAll().Count);
        Assert.Equal(6, store.GetAll().Select(x => x.TrackingNumber).Distinct().Count());
        Assert.All(store.GetAll(), x => Assert.False(x.IsDelivered));
    }

    [Fact]
    public async Task Mark_delivered_updates_list_and_share_uses_correct_summary()
    {
        var store = new DeliveryStore();
        var messenger = new WeakReferenceMessenger();
        var platform = new FakePlatform();
        var vm = new DeliveryListViewModel(store, platform, messenger, platform);
        vm.Activate();
        Assert.Equal("0 delivered / 6 total", vm.Summary);
        var first = vm.Deliveries[0];
        await vm.OpenAsync(first);
        Assert.Equal(first.TrackingNumber, platform.Tracking);
        var detail = new DeliveryDetailsViewModel(store, platform, platform, messenger);
        detail.Load(first.TrackingNumber);
        Assert.True(detail.MarkDeliveredCommand.CanExecute(null));
        await detail.MarkDeliveredCommand.ExecuteAsync(null);
        Assert.False(detail.MarkDeliveredCommand.CanExecute(null));
        Assert.Equal("1 delivered / 6 total", vm.Summary);
        Assert.True(vm.Deliveries[0].IsDelivered);
        Assert.Equal("Delivery marked as delivered", platform.Toast);
        await detail.ShareSummaryCommand.ExecuteAsync(null);
        Assert.Contains(first.TrackingNumber, platform.Shared);
        Assert.Contains("Delivered", platform.Shared);
        vm.Deactivate();
        Assert.False(messenger.IsRegistered<DeliveryChangedMessage>(vm));
    }

    [Fact]
    public void List_refreshes_after_return_even_if_unsubscribed_during_details()
    {
        var store = new DeliveryStore();
        var messenger = new WeakReferenceMessenger();
        var fake = new FakePlatform();
        var list = new DeliveryListViewModel(store, fake, messenger, fake);
        list.Activate();
        var first = list.Deliveries[0];
        list.Deactivate();
        store.MarkDelivered(first.TrackingNumber);
        messenger.Send(new DeliveryChangedMessage(first.TrackingNumber));
        Assert.False(list.Deliveries[0].IsDelivered);
        list.Activate();
        Assert.True(list.Deliveries[0].IsDelivered);
        list.Deactivate();
    }

    [Fact]
    public async Task Migrated_device_feature_has_original_rows_validation_and_message()
    {
        var store = new DeviceStore();
        var messenger = new WeakReferenceMessenger();
        var fake = new FakePlatform();
        var list = new DeviceListViewModel(store, fake, fake, fake, messenger, fake);
        list.Activate();
        Assert.Equal(new[] { "DH-1001", "DH-1002", "DH-1003", "DH-1004" }, list.Devices.Select(x => x.AssetTag));
        var add = new AddDeviceViewModel(store, fake, fake, messenger);
        await add.SaveAsync();
        Assert.Contains("required", add.ErrorMessage);
        add.AssetTag = " dh-1005 ";
        add.Name = "Demo scanner";
        add.BatteryText = "101";
        await add.SaveAsync();
        Assert.Contains("0 to 100", add.ErrorMessage);
        Assert.Equal(4, list.Devices.Count);
        add.BatteryText = "85";
        await add.SaveAsync();
        Assert.Equal(5, list.Devices.Count);
        Assert.Equal("DH-1005", list.Devices.Last().AssetTag);
        Assert.Equal(85, list.Devices.Last().BatteryPercent);
        Assert.True(fake.WentBack);
        list.Deactivate();
        Assert.False(messenger.IsRegistered<DeviceAddedMessage>(list));
    }

    private sealed class FakePlatform : INavigationService, IToastService, IFileShareService, IDeviceInfoService, IAppSettings, IUiDispatcher
    {
        public string Tracking { get; private set; } = "";
        public string Toast { get; private set; } = "";
        public string Shared { get; private set; } = "";
        public bool WentBack { get; private set; }
        public int LaunchCount { get; private set; }
        public string LastSite { get; set; } = "North Warehouse";
        public string GetPlatform() => "Test";
        public string GetDeviceModel() => "Fake";
        public string GetOsVersion() => "1";
        public void RecordLaunch() => LaunchCount++;
        public void Dispatch(Action action) => action();
        public Task GoAsync(string route, string? trackingNumber = null) { Tracking = trackingNumber ?? ""; return Task.CompletedTask; }
        public Task BackAsync() { WentBack = true; return Task.CompletedTask; }
        public Task AlertAsync(string title, string message) => Task.CompletedTask;
        public Task ShowAsync(string message) { Toast = message; return Task.CompletedTask; }
        public Task ShareSummaryAsync(string summary) { Shared = summary; return Task.CompletedTask; }
    }
}
