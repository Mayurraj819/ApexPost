namespace ApexPost.Branch;
public partial class BranchFinderPage : ContentPage
{
    public BranchFinderModel Model { get; }
    public BranchFinderPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
