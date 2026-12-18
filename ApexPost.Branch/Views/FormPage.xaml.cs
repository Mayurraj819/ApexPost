namespace ApexPost.Branch;

public partial class FormPage : ContentPage
{
    public FormPage(FormModel model)
    {
        InitializeComponent();
        BindingContext = model;
    }
}