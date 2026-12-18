namespace ApexPost.Branch;

public partial class DashboardPage : ContentPage
{
    public DashboardPage(DashboardModel model)
    {
        InitializeComponent();
        BindingContext = model;
    }
}