namespace ApexPost.Branch;

public partial class DetailsPage : ContentPage
{
    public DetailsPage(DetailsModel model)
    {
        InitializeComponent();
        BindingContext = model;
    }
}