namespace ApexPost.Branch;
public partial class BagSummaryPage : ContentPage
{
    public BagSummaryModel Model { get; }
    public BagSummaryPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
