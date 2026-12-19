namespace ApexPost.Branch;

public partial class LoginPage : ContentPage
{
    public LoginPage(LoginModel model)
    {
        InitializeComponent();
        BindingContext = model;
    }
}