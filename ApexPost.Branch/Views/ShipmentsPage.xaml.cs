namespace ApexPost.Branch;

public partial class ShipmentsPage : ContentPage
{
    public ShipmentsPage(ShipmentsModel model)
    {
        InitializeComponent();
        BindingContext = model;
    }
}