using DeviceHub.Legacy.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace DeviceHub.Legacy.Views
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class AddDevicePage : ContentPage
    {
        public AddDevicePage()
        {
            InitializeComponent();
            BindingContext = new AddDeviceViewModel();
        }
    }
}
