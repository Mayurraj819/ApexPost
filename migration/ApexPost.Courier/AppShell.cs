using ApexPost.Courier.Migrated.Views;

namespace ApexPost.Courier.Migrated;

public sealed class AppShell : Shell
{
    public AppShell(DeliveryListPage deliveries, DeviceListPage devices)
    {
        FlyoutBehavior = FlyoutBehavior.Disabled;
        Shell.SetBackgroundColor(this, Color.FromArgb("#075C52"));
        Shell.SetForegroundColor(this, Colors.White);
        Shell.SetTitleColor(this, Colors.White);
        Routing.RegisterRoute("delivery-details", typeof(DeliveryDetailsPage));
        Routing.RegisterRoute("add-device", typeof(AddDevicePage));
        var tabs = new TabBar();
        var deliveryTab = new Tab { Title = "Deliveries" };
        deliveryTab.Items.Add(new ShellContent { Route = "deliveries", Title = "Deliveries", Content = deliveries });
        var deviceTab = new Tab { Title = "Devices" };
        deviceTab.Items.Add(new ShellContent { Route = "devices", Title = "Devices", Content = devices });
        tabs.Items.Add(deliveryTab);
        tabs.Items.Add(deviceTab);
        Items.Add(tabs);
    }
}
