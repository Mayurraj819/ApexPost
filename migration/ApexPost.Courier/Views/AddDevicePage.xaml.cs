using ApexPost.Courier.Migrated.ViewModels;

namespace ApexPost.Courier.Migrated.Views;
public partial class AddDevicePage : ContentPage
{
    public AddDevicePage(AddDeviceViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
