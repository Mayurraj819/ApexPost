using ApexPost.Courier.Migrated.Models;
using ApexPost.Courier.Migrated.ViewModels;

namespace ApexPost.Courier.Migrated.Views;

public partial class DeviceListPage : ContentPage
{
    private readonly DeviceListViewModel vm;
    public DeviceListPage(DeviceListViewModel vm)
    {
        InitializeComponent();
        BindingContext = this.vm = vm;
    }
    protected override void OnAppearing() { base.OnAppearing(); vm.Activate(); }
    protected override void OnDisappearing() { vm.Deactivate(); base.OnDisappearing(); }
    private async void OnSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not DeviceItem item) return;
        ((CollectionView)sender).SelectedItem = null;
        await vm.ShowDetailsAsync(item);
    }
}
