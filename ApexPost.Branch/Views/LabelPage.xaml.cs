namespace ApexPost.Branch;
public partial class LabelPage : ContentPage
{
    public LabelModel Model { get; }
    public LabelPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
