namespace ApexPost.Branch;
public partial class LoginPage : ContentPage
{
    public LoginPage() : this("") {}
    public LoginPage(string note) { InitializeComponent(); BindingContext = new LoginModel(App.Service,note); }
}
