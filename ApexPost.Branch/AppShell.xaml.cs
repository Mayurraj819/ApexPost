namespace ApexPost.Branch;
public partial class AppShell : Shell
{
    private static bool registered;
    public AppShell(string user)
    {
        InitializeComponent(); Identity.Text=user;
        Slot0.ContentTemplate=new DataTemplate(typeof(DashboardPage));
        Slot1.ContentTemplate=new DataTemplate(typeof(ShipmentsPage));
        Slot2.ContentTemplate=new DataTemplate(typeof(FormPage));
        Slot3.ContentTemplate=new DataTemplate(typeof(SettingsPage));
        Slot4.ContentTemplate=new DataTemplate(typeof(NotificationsPage));
        if(registered) return;
        Routing.RegisterRoute("shipment-details",typeof(DetailsPage));
        Routing.RegisterRoute("shipment-edit",typeof(FormPage));
        Routing.RegisterRoute("shipment-create",typeof(CreateShipmentPage));
        Routing.RegisterRoute("scanner",typeof(ScannerPage));
        Routing.RegisterRoute("intake",typeof(IntakePage));
        Routing.RegisterRoute("dispatch-bag",typeof(BagPage));
        Routing.RegisterRoute("bag-summary",typeof(BagSummaryPage));
        Routing.RegisterRoute("label",typeof(LabelPage));
        Routing.RegisterRoute("csv-import",typeof(CsvImportPage));
        Routing.RegisterRoute("branch-finder",typeof(BranchFinderPage));
        Routing.RegisterRoute("day-report",typeof(DayReportPage));
        Routing.RegisterRoute("outbox",typeof(OutboxPage));
        registered=true;
    }
}
