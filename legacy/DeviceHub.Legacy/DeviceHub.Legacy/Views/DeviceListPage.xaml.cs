using DeviceHub.Legacy.Models;
using DeviceHub.Legacy.ViewModels;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace DeviceHub.Legacy.Views
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class DeviceListPage : ContentPage
    {
        private readonly DeviceListViewModel _viewModel;

        public DeviceListPage()
        {
            InitializeComponent();
            // MIGRATION POINT: ViewModel created with "new" (-> injected through the constructor)
            BindingContext = _viewModel = new DeviceListViewModel();
        }

        private void OnItemTapped(object sender, ItemTappedEventArgs e)
        {
            _viewModel.ShowDetailsCommand.Execute(e.Item as DeviceItem);
            ((ListView)sender).SelectedItem = null;
        }
    }
}
