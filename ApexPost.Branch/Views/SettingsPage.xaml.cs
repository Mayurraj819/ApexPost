namespace ApexPost.Branch;

public partial class SettingsPage : ContentPage
{
    public SettingsPage(SettingsModel model)
    {
        InitializeComponent();
        BindingContext = model;
    }
}