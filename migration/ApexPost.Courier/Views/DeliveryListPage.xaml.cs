using ApexPost.Courier.Migrated.ViewModels;
using ApexPost.Courier.Migrated.Models;

namespace ApexPost.Courier.Migrated.Views;

public partial class DeliveryListPage : ContentPage
{
    private readonly DeliveryListViewModel vm;
    public DeliveryListPage(DeliveryListViewModel vm)
    {
        InitializeComponent();
        BindingContext = this.vm = vm;
    }
    protected override void OnAppearing() { base.OnAppearing(); vm.Activate(); }
    protected override void OnDisappearing() { vm.Deactivate(); base.OnDisappearing(); }
    private async void OnSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Delivery delivery) return;
        ((CollectionView)sender).SelectedItem = null;
        await vm.OpenAsync(delivery);
    }
}
