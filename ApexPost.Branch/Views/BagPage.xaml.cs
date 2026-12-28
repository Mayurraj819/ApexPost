namespace ApexPost.Branch;
public partial class BagPage : ContentPage
{
    public BagModel Model { get; }
    public BagPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
