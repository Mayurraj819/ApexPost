namespace ApexPost.Branch;
public partial class CsvImportPage : ContentPage
{
    public CsvImportModel Model { get; }
    public CsvImportPage() { Model = new(App.Service); InitializeComponent(); BindingContext = Model; }
}
