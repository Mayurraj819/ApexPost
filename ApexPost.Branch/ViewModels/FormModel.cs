namespace ApexPost.Branch;

public sealed class FormModel : Screen
{
    public bool Editing { get; }
    public bool Creating => !Editing;
    public string Heading => Editing ? "Edit shipment" : "New shipment";
    public DeliveryStatus[] Statuses { get; } = Enum.GetValues<DeliveryStatus>();
    public DeliveryStatus Status { get; set; }
    private readonly DeliveryStatus original;
    public AsyncRelayCommand Save { get; }
    public AsyncRelayCommand Cancel { get; }
    public AsyncRelayCommand Delete { get; }
    public AsyncRelayCommand Change { get; }

    private string _TrackingNumber = "";
    public string TrackingNumber { get => _TrackingNumber; set { SetProperty(ref _TrackingNumber, value); Recheck(); } }
    public string TrackingNumberError { get; private set; } = "";
    private string _RecipientName = "";
    public string RecipientName { get => _RecipientName; set { SetProperty(ref _RecipientName, value); Recheck(); } }
    public string RecipientNameError { get; private set; } = "";
    private string _RecipientPhone = "";
    public string RecipientPhone { get => _RecipientPhone; set { SetProperty(ref _RecipientPhone, value); Recheck(); } }
    public string RecipientPhoneError { get; private set; } = "";
    private string _Address = "";
    public string Address { get => _Address; set { SetProperty(ref _Address, value); Recheck(); } }
    public string AddressError { get; private set; } = "";
    private string _City = "";
    public string City { get => _City; set { SetProperty(ref _City, value); Recheck(); } }
    public string CityError { get; private set; } = "";
    private string _WeightKg = "";
    public string WeightKg { get => _WeightKg; set { SetProperty(ref _WeightKg, value); Recheck(); } }
    public string WeightKgError { get; private set; } = "";

    protected override void Validation(string field, string value)
    {
        switch (field.ToLowerInvariant())
        {
            case "trackingnumber": TrackingNumberError = value; Notify(nameof(TrackingNumberError)); break;
            case "recipientname": RecipientNameError = value; Notify(nameof(RecipientNameError)); break;
            case "recipientphone": RecipientPhoneError = value; Notify(nameof(RecipientPhoneError)); break;
            case "address": AddressError = value; Notify(nameof(AddressError)); break;
            case "city": CityError = value; Notify(nameof(CityError)); break;
            case "weightkg": WeightKgError = value; Notify(nameof(WeightKgError)); break;
            default: base.Validation(field, value); break;
        }
    }

    private void ResetErrors()
    {
        TrackingNumberError = RecipientNameError = RecipientPhoneError = AddressError = CityError = WeightKgError = "";
        Notify(string.Empty);
    }

    public FormModel(IShipmentDataService service, ShipmentV2? row = null) : base(service)
    {
        Editing = row != null;
        if (row != null)
        {
            TrackingNumber = row.TrackingNumber;
            RecipientName = row.Recipient.Name;
            RecipientPhone = row.Recipient.Phone;
            Address = row.Recipient.Address;
            City = row.Recipient.City;
            WeightKg = row.WeightKg.ToString();
            original = Status = row.Status;
        }
        Save = CommandFor(async _ =>
        {
            ResetErrors();
            if (!double.TryParse(WeightKg, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.CurrentCulture, out var weight) || !double.IsFinite(weight))
            {
                Validation(nameof(WeightKg), "Enter a numeric weight.");
                return;
            }
            await Data.Save(new() { TrackingNumber = TrackingNumber.Trim(), RecipientName = RecipientName.Trim(),
                RecipientPhone = RecipientPhone.Trim(), Address = Address.Trim(), City = City.Trim(), WeightKg = weight }, Editing);
            await Finish();
        }, () => !new[] { TrackingNumber, RecipientName, RecipientPhone, Address, City, WeightKg }.Any(string.IsNullOrWhiteSpace));

        Cancel = CommandFor(async _ =>
        {
            if (Editing) await Shell.Current.Navigation.PopAsync();
            else await Finish();
        });
        Delete = CommandFor(async _ =>
        {
            if (!await Shell.Current.DisplayAlertAsync("Delete shipment?", TrackingNumber, "Delete", "Keep")) return;
            await Data.Delete(TrackingNumber);
            await Finish();
        }, () => Editing);
        Change = CommandFor(async _ =>
        {
            if (Status == original) { Message = "Choose a different status."; return; }
            if (!await Shell.Current.DisplayAlertAsync("Update status only?", "Unsaved field changes will be discarded.", "Update", "Cancel")) return;
            await Data.Change(TrackingNumber, Status);
            await Finish();
        }, () => Editing);
    }

    private async Task Finish()
    {
        if (Editing) await Shell.Current.Navigation.PopToRootAsync();
        else
        {
            TrackingNumber = RecipientName = RecipientPhone = Address = City = WeightKg = "";
            ResetErrors();
            await Shell.Current.GoToAsync("//shipments");
        }
    }
}