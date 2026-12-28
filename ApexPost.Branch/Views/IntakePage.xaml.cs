namespace ApexPost.Branch;
public partial class IntakePage : ContentPage
{
    public IntakeModel Model { get; }
    public IntakePage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
