namespace ApexPost.Branch;

public partial class AppShell : Shell
{
    public AppShell(IShipmentDataService service, string user)
    {
        InitializeComponent();
        Identity.Text = user;
        Slot0.ContentTemplate = new DataTemplate(() => new DashboardPage(new DashboardModel(service)));
        Slot1.ContentTemplate = new DataTemplate(() => new ShipmentsPage(new ShipmentsModel(service)));
        Slot2.ContentTemplate = new DataTemplate(() => new FormPage(new FormModel(service)));
        Slot3.ContentTemplate = new DataTemplate(() => new SettingsPage(new SettingsModel(service)));
    }
}