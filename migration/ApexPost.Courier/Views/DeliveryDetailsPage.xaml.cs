using ApexPost.Courier.Migrated.ViewModels;

namespace ApexPost.Courier.Migrated.Views;
public partial class DeliveryDetailsPage : ContentPage, IQueryAttributable
{
    private readonly DeliveryDetailsViewModel vm;
    public DeliveryDetailsPage(DeliveryDetailsViewModel vm)
    {
        InitializeComponent();
        BindingContext = this.vm = vm;
    }
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("trackingNumber", out var value) && value is string tracking)
            vm.Load(tracking);
    }
}
