namespace ApexPost.Branch;
public partial class SettingsPage : ContentPage
{
    public SettingsModel Model { get; }
    public SettingsPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
