namespace ApexPost.Branch;
public partial class DashboardPage : ContentPage
{
    public DashboardModel Model { get; }
    public DashboardPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
