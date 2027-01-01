namespace ApexPost.Branch;

public sealed partial class LoginModel : Screen
{
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SubmitCommand))] public partial string User { get; set; } = "";
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(SubmitCommand))] public partial string Password { get; set; } = "";
    public LoginModel(IShipmentDataService service, string note) : base(service) => Message = note;
    private bool CanSubmit() => !string.IsNullOrWhiteSpace(User) && !string.IsNullOrWhiteSpace(Password) && Ready;
    [RelayCommand(CanExecute = nameof(CanSubmit), AllowConcurrentExecutions = false)]
    private Task Submit() => Run(async () =>
    {
        var name = User.Trim(); var role = await Data.SignIn(name, Password);
        Password = ""; App.Enter($"{name} · {role}");
    }, false);
}

public sealed partial class DashboardModel(IShipmentDataService service) : Screen(service)
{
    [ObservableProperty] public partial int Total { get; set; }
    [ObservableProperty] public partial int Transit { get; set; }
    [ObservableProperty] public partial int Delivered { get; set; }
    [ObservableProperty] public partial int Failed { get; set; }
    [RelayCommand] private Task Go(string route) => Shell.Current.GoToAsync(route is "new" or "shipments" ? "//" + route : route);
    protected override async Task LoadCore()
    {
        var pages = await Task.WhenAll(Data.List(1, null, null), Data.List(1, DeliveryStatus.InTransit, null),
            Data.List(1, DeliveryStatus.Delivered, null), Data.List(1, DeliveryStatus.Failed, null));
        (Total, Transit, Delivered, Failed) = (pages[0].TotalCount, pages[1].TotalCount, pages[2].TotalCount, pages[3].TotalCount);
    }
}

public sealed partial class ShipmentsModel(IShipmentDataService service) : Screen(service)
{
    public ObservableCollection<ShipmentV2> Items { get; } = [];
    [ObservableProperty] public partial string City { get; set; } = "";
    [ObservableProperty] public partial string Filter { get; set; } = "All";
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(NextCommand)), NotifyCanExecuteChangedFor(nameof(PreviousCommand))]
    public partial int Number { get; set; } = 1;
    [ObservableProperty] public partial string Summary { get; set; } = "";
    [ObservableProperty] public partial string OfflineState { get; set; } = "";
    [ObservableProperty] public partial string Updated { get; set; } = "";
    [RelayCommand] private Task SendNow() => App.Offline.SendAsync();
    [RelayCommand] private Task Outbox() => Shell.Current.GoToAsync("outbox");
    public void RefreshOfflineStatus()
    {
        OfflineState = $"Waiting to send ({App.Offline.Waiting}) · {(App.Offline.Online ? "Online" : "Offline")}";
        Updated = App.Offline.LastUpdated is { } time ? $"Last updated: {time.LocalDateTime:g}" : "Last updated: not yet";
    }
    public void ReloadCached()
    {
        RefreshOfflineStatus();
        if (!IsBusy && Data is OfflineShipmentDataService offline)
        {
            var status = Enum.TryParse<DeliveryStatus>(Filter, out var value) ? value : (DeliveryStatus?)null;
            Apply(offline.CachedPage(Number, status, appliedCity), Filter, appliedCity);
        }
    }
    private string? appliedCity;
    private int total;
    protected override Task LoadCore() => Fetch(Number, Filter, appliedCity);
    [RelayCommand] private Task Search(string? filter) => Run(() => Fetch(1, filter ?? Filter, string.IsNullOrWhiteSpace(City) ? null : City.Trim()));
    private bool HasNext() => Number * 10 < total;
    private bool HasPrevious() => Number > 1;
    [RelayCommand(CanExecute = nameof(HasNext))] private Task Next() => Run(() => Fetch(Number + 1, Filter, appliedCity));
    [RelayCommand(CanExecute = nameof(HasPrevious))] private Task Previous() => Run(() => Fetch(Number - 1, Filter, appliedCity));
    [RelayCommand] private Task Open(ShipmentV2? row) => row is null ? Task.CompletedTask : Shell.Current.GoToAsync(Routes.WithTracking("shipment-details", row.TrackingNumber));
    [RelayCommand] private Task Create() => Shell.Current.GoToAsync("//new");
    private async Task Fetch(int page, string filter, string? city)
    {
        var status = Enum.TryParse<DeliveryStatus>(filter, out var value) ? value : (DeliveryStatus?)null;
        if (Data is OfflineShipmentDataService offline)
        {
            var cached = offline.CachedPage(page, status, city);
            if (cached.Items.Count != 0) Apply(cached, filter, city);
        }
        var result = await Data.List(page, status, city);
        if (page > 1 && result.Items.Count == 0) result = await Data.List(1, status, city);
        Apply(result, filter, city);
        RefreshOfflineStatus();
    }
    private void Apply(PageResponseOfShipmentV2 result, string filter, string? city)
    {
        Items.Clear(); foreach (var row in result.Items) Items.Add(row);
        (Number, Filter, appliedCity, total) = (result.Page, filter, city, result.TotalCount);
        Summary = $"{Filter} · {total} results · Page {Number}";
        NextCommand.NotifyCanExecuteChanged(); PreviousCommand.NotifyCanExecuteChanged();
    }
}

public sealed partial class DetailsModel(IShipmentDataService service) : Screen(service), IQueryAttributable
{
    [ObservableProperty] public partial ShipmentV2? Row { get; set; }
    public ObservableCollection<ScanResponse> Scans { get; } = [];
    public ObservableCollection<IntakeRecord> Intakes { get; } = [];
    [ObservableProperty] public partial bool History { get; set; }
    [ObservableProperty] public partial string Updated { get; set; } = "";
    public void ReloadCached()
    {
        if (!IsBusy && !App.Offline.Online) Row = App.Offline.CachedShipment(tracking);
        Updated = App.Offline.LastUpdated is { } time ? $"Last updated: {time.LocalDateTime:g}" : "Last updated: not yet";
        if (!IsBusy)
        {
            Intakes.Clear();
            foreach (var record in App.Offline.IntakeRecords().Where(x => x.TrackingNumber == tracking).OrderByDescending(x => x.ReceivedAt)) Intakes.Add(record);
        }
    }
    private string tracking = "";
    public void ApplyQueryAttributes(IDictionary<string, object> query) => tracking = Routes.Read(query, "trackingNumber", tracking);
    protected override async Task LoadCore()
    {
        if (string.IsNullOrEmpty(tracking)) return;
        Row = App.Offline.CachedShipment(tracking);
        Row = await Data.Get(tracking);
        Updated = App.Offline.LastUpdated is { } time ? $"Last updated: {time.LocalDateTime:g}" : "Last updated: not yet";
        Scans.Clear(); foreach (var scan in await Data.Scans(tracking)) Scans.Add(scan);
        Intakes.Clear(); foreach (var record in App.Offline.IntakeRecords().Where(x => x.TrackingNumber == tracking).OrderByDescending(x => x.ReceivedAt)) Intakes.Add(record);
    }
    [RelayCommand] private void Switch(string mode) => History = mode == "history";
    [RelayCommand] private Task BackToShipments() => Shell.Current.GoToAsync("..");
    [RelayCommand] private Task Edit() => Shell.Current.GoToAsync(Routes.WithTracking("shipment-edit", tracking) + "&edit=true");
    [RelayCommand] private Task Intake() => Shell.Current.GoToAsync(Routes.WithTracking("intake", tracking));
    [RelayCommand] private Task Label() => Shell.Current.GoToAsync(Routes.WithTracking("label", tracking));
}

public sealed partial class SettingsModel : Screen
{
    public string[] Themes { get; } = ["System", "Light", "Dark"];
    [ObservableProperty] public partial string Theme { get; set; } = App.ThemeMode;
    [ObservableProperty] public partial int BagLimit { get; set; } = Preferences.Default.Get("bag-limit", 20);
    public int[] Limits { get; } = [5, 10, 20, 30, 50, 100];
    public SettingsModel(IShipmentDataService service) : base(service) { }
    partial void OnThemeChanged(string value) => App.Theme(value);
    partial void OnBagLimitChanged(int value) => Preferences.Default.Set("bag-limit", value);
    [RelayCommand] private void SignOut() => App.LogOut("");
}
