namespace ApexPost.Branch;
public partial class DayReportPage : ContentPage
{
    public DayReportModel Model { get; }
    public DayReportPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
