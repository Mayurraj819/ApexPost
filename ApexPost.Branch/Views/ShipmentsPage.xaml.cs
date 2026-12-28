namespace ApexPost.Branch;
public partial class ShipmentsPage : ContentPage
{
    public ShipmentsModel Model { get; }
    public ShipmentsPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
