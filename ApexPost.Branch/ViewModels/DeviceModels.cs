using System.Diagnostics;
using System.Text.Json;
namespace ApexPost.Branch;

public sealed partial class ScannerModel(IShipmentDataService service) : Screen(service), IQueryAttributable
{
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SubmitCommand))] public partial string ManualValue { get; set; } = "";
    [ObservableProperty] public partial string DecodedValue { get; set; } = "";
    [ObservableProperty] public partial string Status { get; set; } = "Ready to scan";
    [ObservableProperty] public partial Color FeedbackColor { get; set; } = Colors.Gray;
    [ObservableProperty] public partial bool CanCreate { get; set; }
    [ObservableProperty] public partial bool BagMode { get; set; }
    [ObservableProperty] public partial string BagCount { get; set; } = "";
    [ObservableProperty] public partial bool CameraEnabled { get; set; }
    [ObservableProperty] public partial bool TorchOn { get; set; }
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasDecodeTime))] public partial long DecodeMs { get; set; }
    public bool HasDecodeTime => DecodeMs > 0;
    private DispatchBag? bag;
    private string purpose = "find";
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        purpose = Routes.Read(query, "purpose", "find");
        bag = query.TryGetValue("bag", out var value) ? value as DispatchBag : null;
        BagMode = purpose == "bag" && bag != null; UpdateCount();
    }
    private bool CanSubmit() => TrackingRules.IsValid(ManualValue);
    [RelayCommand(CanExecute = nameof(CanSubmit), AllowConcurrentExecutions = false)]
    private Task Submit() => Accept(ManualValue, false);

    // The Windows camera reader is unsupported by ZXing MAUI, but still-image
    // decoding uses the same ZXing engine and the same Accept flow as Android.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task PickImage()
    {
#if WINDOWS
        if (IsBusy) return;
        string? decoded = null;
        await Run(async () =>
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Select a photo or screenshot of a barcode",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    [DevicePlatform.WinUI] = [".png", ".jpg", ".jpeg", ".bmp"]
                })
            });
            if (file is null) return;

            CanCreate = false;
            DecodedValue = "";
            DecodeMs = 0;
            FeedbackColor = Colors.Gray;
            Status = "Decoding image...";
            var watch = Stopwatch.StartNew();
            try
            {
                decoded = await BarcodeImageDecoder.DecodeAsync(file);
                if (string.IsNullOrWhiteSpace(decoded))
                {
                    Status = "No QR code or Code 128 barcode found. Try a clearer image.";
                    Feedback(false);
                }
            }
            finally
            {
                DecodeMs = Math.Max(1L, watch.ElapsedMilliseconds);
                if (Status == "Decoding image...") Status = "Image processed.";
                if (string.IsNullOrWhiteSpace(decoded)) Feedback(false);
            }
        }, false);
        // Run clears IsBusy before Accept performs the existing lookup/dispatch logic.
        if (!string.IsNullOrWhiteSpace(decoded))
            await Accept(decoded, true);
#else
        await Task.CompletedTask;
#endif
    }
    public async Task Accept(string raw, bool fromBarcode)
    {
        if (IsBusy) return;
        DecodedValue = raw; CanCreate = false;
        var number = TrackingRules.Normalize(raw);
        if (!TrackingRules.IsValid(number))
        {
            Status = fromBarcode ? "Decoded successfully — not an ApexPost tracking number." : "Enter APX- and eight digits.";
            Feedback(false); return;
        }
        if (purpose == "intake")
        {
            Feedback(true); await Shell.Current.GoToAsync("..", new ShellNavigationQueryParameters { ["scannedValue"] = number }); return;
        }
        await Run(async () =>
        {
            if (bag != null)
            {
                if (bag.Items.Any(x => x.TrackingNumber == number)) { bag.DuplicatesRejected++; Status = "Duplicate rejected: " + number; Feedback(false); return; }
                if (bag.Items.Count >= bag.Limit) { Status = "Bag full. Return and close the bag."; Feedback(false); return; }
            }
            ShipmentV2 row;
            try { row = await Data.Get(number); }
            catch (ApiException ex) when (ex.StatusCode == 404)
            {
                if (bag != null) { bag.UnknownRejected++; Status = "Unknown shipment rejected: " + number; Feedback(false); }
                else { Status = "Shipment not found. Create it?"; CanCreate = true; Feedback(false); }
                return;
            }
            if (bag != null)
            {
                bag.Items.Add(new(row.TrackingNumber,row.Recipient.City,row.WeightKg)); UpdateCount();
                Status = "Accepted: " + number; Feedback(true); return;
            }
            Feedback(true);
            await Shell.Current.GoToAsync(Routes.WithTracking("../shipment-details", number));
        }, false);
    }
    [RelayCommand] private Task Create() => CanCreate ? Shell.Current.GoToAsync(Routes.WithTracking("../shipment-create", TrackingRules.Normalize(DecodedValue))) : Task.CompletedTask;
    [RelayCommand] private Task Done() => Shell.Current.GoToAsync("..", new ShellNavigationQueryParameters { ["scannedValue"] = DecodedValue });
    [RelayCommand] private void Torch() { if (CameraEnabled) TorchOn = !TorchOn; }
    private void UpdateCount() { if (bag != null) BagCount = $"{bag.Items.Count} of {bag.Limit}"; }
    private void Feedback(bool good)
    {
        FeedbackColor = good ? Colors.SeaGreen : Colors.IndianRed;
#if ANDROID
        try { Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(good ? 80 : 220)); } catch (FeatureNotSupportedException) { }
#endif
    }
}

public sealed partial class IntakeModel(IShipmentDataService service) : Screen(service), IQueryAttributable
{
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SaveCommand))] public partial string TrackingNumber { get; set; } = "";
    public string[] Conditions { get; } = ["Good","Damaged","Wet","Opened"];
    public string[] Accuracies { get; } = ["Medium","High"];
    [ObservableProperty] public partial string Condition { get; set; } = "Good";
    [ObservableProperty] public partial string Notes { get; set; } = "";
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SaveCommand))] public partial string PhotoPath { get; set; } = "";
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SaveCommand))] public partial GpsFix? Fix { get; set; }
    [ObservableProperty] public partial string Accuracy { get; set; } = "High";
    [ObservableProperty] public partial bool ReducePhoto { get; set; } = true;
    [ObservableProperty] public partial string PhotoSizes { get; set; } = "No photo captured";
    [ObservableProperty] public partial string LocationStatus { get; set; } = "No location captured";
    public string PhotoButton => DeviceInfo.Platform == DevicePlatform.WinUI ? "Pick photo (Windows fallback)" : "Take / retake photo";
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        TrackingNumber = Routes.Read(query,"trackingNumber",TrackingNumber);
        var scanned = Routes.Read(query,"scannedValue");
        if (scanned.Length > 0) Message = scanned == TrackingNumber ? "Shipment confirmed." : "Scanned value does not match this shipment.";
    }
    [RelayCommand] private Task Photo() => Run(async () =>
    {
        var result = await ParcelCamera.Capture(ReducePhoto);
        if (result is null) return;
        ParcelCamera.Remove(PhotoPath); PhotoPath = result.Path;
        PhotoSizes = $"Original: {result.OriginalBytes:N0} bytes · Stored: {result.StoredBytes:N0} bytes";
    },false);
    [RelayCommand] private Task RemovePhoto() => Run(() => { ParcelCamera.Remove(PhotoPath); PhotoPath=""; PhotoSizes="No photo captured"; return Task.CompletedTask; });
    [RelayCommand(AllowConcurrentExecutions = false, IncludeCancelCommand = true)]
    private Task Locate(CancellationToken ct) => Run(async () =>
    {
        Fix = null; LocationStatus = "Getting current fix...";
        try { Fix = await DeviceLocation.Get(Accuracy,ct); LocationStatus = $"Fix in {Fix.ElapsedMs:N0} ms"; }
        finally { if (Fix is null) LocationStatus = "No current location captured"; }
    },false);
    [RelayCommand] private Task Discard() => Run(async () =>
    {
        if (!await Shell.Current.DisplayAlertAsync("Discard intake?","Unsaved photo will be removed.","Discard","Keep editing")) return;
        ParcelCamera.Remove(PhotoPath); PhotoPath=""; await Shell.Current.GoToAsync("..");
    },false);
    [RelayCommand] private Task VerifyScan() => Shell.Current.GoToAsync("scanner?purpose=intake");
    private bool CanSave() => TrackingRules.IsValid(TrackingNumber) && !string.IsNullOrEmpty(PhotoPath) && (Fix != null || DeviceInfo.Platform == DevicePlatform.WinUI);
    [RelayCommand(CanExecute = nameof(CanSave), AllowConcurrentExecutions = false)]
    private Task Save() => Run(async () =>
    {
        await App.Offline.SaveIntakeAsync(new(TrackingNumber,Condition,Notes,PhotoPath,DateTimeOffset.Now,Fix));
        PhotoPath=""; await Shell.Current.GoToAsync("..");
    },false);
}
public sealed partial class BagModel(IShipmentDataService service) : Screen(service), IQueryAttributable
{
    public DispatchBag Bag { get; private set; } = new();
    public ObservableCollection<BagGroup> Groups { get; } = [];
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(CloseCommand))] public partial int Count { get; set; }
    [ObservableProperty] public partial int Limit { get; set; }
    [ObservableProperty] public partial string Rejected { get; set; } = "";
    public void ApplyQueryAttributes(IDictionary<string,object> query) => Refresh();
    protected override Task LoadCore() { Refresh(); return Task.CompletedTask; }
    private void Refresh()
    {
        Groups.Clear(); foreach (var group in Bag.Items.GroupBy(x => x.City).OrderBy(x => x.Key)) Groups.Add(new(group.Key,group));
        Count=Bag.Items.Count; Limit=Bag.Limit; Rejected=$"Duplicates: {Bag.DuplicatesRejected} · Unknown: {Bag.UnknownRejected}";
    }
    [RelayCommand] private Task Scan() => Shell.Current.GoToAsync("scanner?purpose=bag",new ShellNavigationQueryParameters { ["bag"]=Bag });
    private bool HasItems() => Count>0;
    [RelayCommand(CanExecute = nameof(HasItems), AllowConcurrentExecutions = false)]
    private Task Close() { Bag.EndedAt=DateTimeOffset.Now; return Shell.Current.GoToAsync("../bag-summary",new ShellNavigationQueryParameters { ["bag"]=Bag }); }
}
public sealed partial class BagSummaryModel(IShipmentDataService service) : Screen(service), IQueryAttributable
{
    [ObservableProperty] public partial DispatchBag? Bag { get; set; }
    [ObservableProperty] public partial string Summary { get; set; } = "";
    public void ApplyQueryAttributes(IDictionary<string,object> query)
    {
        if (query.TryGetValue("bag",out var obj) && obj is DispatchBag value)
        { Bag=value; Summary=$"{value.Items.Count} shipments · {value.DuplicatesRejected} duplicates · {value.UnknownRejected} unknown"; }
    }
    [RelayCommand] private Task Finish() => Shell.Current.GoToAsync("//dashboard");
}
public sealed partial class LabelModel(IShipmentDataService service) : Screen(service), IQueryAttributable
{
    [ObservableProperty] public partial ShipmentV2? Row { get; set; }
    [ObservableProperty] public partial string TrackingNumber { get; set; } = "";
    public void ApplyQueryAttributes(IDictionary<string,object> query) => TrackingNumber=Routes.Read(query,"trackingNumber",TrackingNumber);
    protected override async Task LoadCore() { if (TrackingRules.IsValid(TrackingNumber)) Row=await Data.Get(TrackingNumber); }
}
public sealed partial class BranchFinderModel(IShipmentDataService service) : Screen(service)
{
    public ObservableCollection<BranchDistance> Branches { get; } = [];
    public string[] Accuracies { get; } = ["Medium","High"];
    [ObservableProperty] public partial string Accuracy { get; set; } = "High";
    [ObservableProperty] public partial GpsFix? Fix { get; set; }
    [ObservableProperty] public partial string LocationStatus { get; set; } = "Find branches using your current location.";
    [ObservableProperty] public partial BranchDistance? Selected { get; set; }
    partial void OnSelectedChanged(BranchDistance? value)
    {
        if (value is null) return;
        _ = Shell.Current.DisplayAlertAsync(value.Branch.Name,$"{value.Branch.City}\n{value.Branch.Latitude:F6}, {value.Branch.Longitude:F6}\n{value.Metres/1000:F2} km","OK");
        Selected=null;
    }
    [RelayCommand(AllowConcurrentExecutions = false, IncludeCancelCommand = true)]
    private Task Locate(CancellationToken ct) => Run(async () =>
    {
        Fix=null; Branches.Clear();
        Fix=await DeviceLocation.Get(Accuracy,ct);
        LocationStatus=$"Fix in {Fix.ElapsedMs:N0} ms · Accuracy {Fix.Accuracy:F0} m";
        var branches = await App.Offline.BranchesAsync(ct);
        if (App.Offline.BranchLocationsUpdated is { } updated)
            LocationStatus += $" · Last updated: {updated.LocalDateTime:g}";
        var current=new Location(Fix.Latitude,Fix.Longitude);
        foreach(var row in branches.Select(b=>new BranchDistance(b,Location.CalculateDistance(current,new Location(b.Latitude,b.Longitude),DistanceUnits.Kilometers)*1000)).OrderBy(x=>x.Metres)) Branches.Add(row);
    },false);
}
