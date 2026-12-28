namespace ApexPost.Branch;
public partial class FormPage : ContentPage
{
    public FormModel Model { get; }
    public FormPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
