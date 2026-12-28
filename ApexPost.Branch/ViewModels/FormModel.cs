using System.Globalization;
namespace ApexPost.Branch;
public sealed partial class FormModel(IShipmentDataService service) : Screen(service), IQueryAttributable
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Creating)), NotifyPropertyChangedFor(nameof(Heading))]
    public partial bool Editing { get; set; }
    public bool Creating => !Editing;
    public string Heading => Editing ? "Edit shipment" : "New shipment";
    public DeliveryStatus[] Statuses { get; } = Enum.GetValues<DeliveryStatus>();
    [ObservableProperty] public partial DeliveryStatus Status { get; set; }
    private DeliveryStatus original;
    private bool loaded;
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SaveCommand))] public partial string TrackingNumber { get; set; } = "";
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SaveCommand))] public partial string RecipientName { get; set; } = "";
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SaveCommand))] public partial string RecipientPhone { get; set; } = "";
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SaveCommand))] public partial string Address { get; set; } = "";
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SaveCommand))] public partial string City { get; set; } = "";
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SaveCommand))] public partial string WeightKg { get; set; } = "";
    [ObservableProperty] public partial string TrackingNumberError { get; set; } = "";
    [ObservableProperty] public partial string RecipientNameError { get; set; } = "";
    [ObservableProperty] public partial string RecipientPhoneError { get; set; } = "";
    [ObservableProperty] public partial string AddressError { get; set; } = "";
    [ObservableProperty] public partial string CityError { get; set; } = "";
    [ObservableProperty] public partial string WeightKgError { get; set; } = "";

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        Editing = Routes.Read(query, "edit", "false") == "true";
        TrackingNumber = Routes.Read(query, "trackingNumber", TrackingNumber);
    }
    protected override async Task LoadCore()
    {
        if (!Editing || loaded) return;
        var row = await Data.Get(TrackingNumber);
        RecipientName = row.Recipient.Name; RecipientPhone = row.Recipient.Phone;
        Address = row.Recipient.Address; City = row.Recipient.City; WeightKg = row.WeightKg.ToString(CultureInfo.CurrentCulture);
        original = Status = row.Status; loaded = true;
    }
    protected override void Validation(string field, string value)
    {
        switch(field.ToLowerInvariant())
        {
            case "trackingnumber": TrackingNumberError=value; break;
            case "recipientname": RecipientNameError=value; break;
            case "recipientphone": RecipientPhoneError=value; break;
            case "address": AddressError=value; break;
            case "city": CityError=value; break;
            case "weightkg": WeightKgError=value; break;
            default: base.Validation(field,value); break;
        }
    }
    private bool CanSave() => TrackingRules.IsValid(TrackingNumber) &&
        !new[]{ RecipientName, RecipientPhone, Address, City, WeightKg }.Any(string.IsNullOrWhiteSpace);
    [RelayCommand(CanExecute = nameof(CanSave), AllowConcurrentExecutions = false)]
    private Task Save() => Run(async () =>
    {
        TrackingNumberError = RecipientNameError = RecipientPhoneError = AddressError = CityError = WeightKgError = "";
        if (!double.TryParse(WeightKg, NumberStyles.Float, CultureInfo.CurrentCulture, out var weight) || !double.IsFinite(weight) || weight < .1 || weight > 70)
        { WeightKgError = "Enter weight between 0.1 and 70 kg."; return; }
        await Data.Save(new() { TrackingNumber=TrackingNumber.Trim(), RecipientName=RecipientName.Trim(),
            RecipientPhone=RecipientPhone.Trim(), Address=Address.Trim(), City=City.Trim(), WeightKg=weight }, Editing);
        await Finish();
    }, false);
    [RelayCommand] private Task Cancel() => Editing || Shell.Current.Navigation.NavigationStack.Count > 1 ? Shell.Current.GoToAsync("..") : Finish();
    [RelayCommand] private Task Delete() => Run(async () =>
    {
        if (!Editing || !await Shell.Current.DisplayAlertAsync("Delete shipment?", TrackingNumber, "Delete", "Keep")) return;
        await Data.Delete(TrackingNumber); await Shell.Current.GoToAsync("//shipments");
    }, false);
    [RelayCommand] private Task Change() => Run(async () =>
    {
        if (!Editing || Status == original) { Message = "Choose a different status."; return; }
        if (!await Shell.Current.DisplayAlertAsync("Update status only?", "Unsaved field changes will be discarded.", "Update", "Cancel")) return;
        await Data.Change(TrackingNumber, Status); await Finish();
    }, false);
    private Task Finish()
    {
        if (Editing) return Shell.Current.GoToAsync("..");
        TrackingNumber=RecipientName=RecipientPhone=Address=City=WeightKg="";
        return Shell.Current.GoToAsync("//shipments");
    }
}
