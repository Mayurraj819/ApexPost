namespace ApexPost.Branch;
public partial class DetailsPage : ContentPage
{
    public DetailsModel Model { get; }
    public DetailsPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
