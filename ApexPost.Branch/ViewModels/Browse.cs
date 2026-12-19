namespace ApexPost.Branch;

public sealed class LoginModel : Screen
{
    private string user = "", password = "";
    public string User { get => user; set { SetProperty(ref user, value); Recheck(); } }
    public string Password { get => password; set { SetProperty(ref password, value); Recheck(); } }
    public string[] Roles { get; } = ["Admin", "Courier"];
    public string Role { get; set; } = "Admin";
    public AsyncRelayCommand Submit { get; }
    public LoginModel(IShipmentDataService service, string note) : base(service)
    {
        Message = note;
        Submit = CommandFor(async _ =>
        {
            var name = User.Trim();
            var role = Role;
            await Data.SignIn(name, Password, role);
            Password = "";
            App.Enter($"{name} · {role}");
        }, () => !string.IsNullOrWhiteSpace(User) && !string.IsNullOrWhiteSpace(Password));
    }
}

public sealed class DashboardModel : Screen
{
    public int Total { get; private set; }
    public int Transit { get; private set; }
    public int Delivered { get; private set; }
    public int Failed { get; private set; }
    public AsyncRelayCommand Go { get; }
    public DashboardModel(IShipmentDataService service) : base(service)
    {
        Go = CommandFor(route => Shell.Current.GoToAsync("//" + route));
        Load = CommandFor(async _ =>
        {
            var pages = await Task.WhenAll(Data.List(1, null, null), Data.List(1, DeliveryStatus.InTransit, null),
                Data.List(1, DeliveryStatus.Delivered, null), Data.List(1, DeliveryStatus.Failed, null));
            (Total, Transit, Delivered, Failed) = (pages[0].TotalCount, pages[1].TotalCount, pages[2].TotalCount, pages[3].TotalCount);
            Notify(string.Empty);
        });
    }
}

public sealed class ShipmentsModel : Screen
{
    public ObservableCollection<ShipmentV2> Items { get; } = [];
    public string City { get; set; } = "";
    public string Filter { get; private set; } = "All";
    public int Number { get; private set; } = 1;
    public string Summary { get; private set; } = "";
    public AsyncRelayCommand Search { get; }
    public AsyncRelayCommand Next { get; }
    public AsyncRelayCommand Previous { get; }
    public AsyncRelayCommand Open { get; }
    public AsyncRelayCommand Create { get; }
    private string? appliedCity;
    private int total;

    public ShipmentsModel(IShipmentDataService service) : base(service)
    {
        Load = CommandFor(_ => Fetch(Number, Filter, appliedCity));
        Search = CommandFor(p => Fetch(1, p as string ?? Filter, string.IsNullOrWhiteSpace(City) ? null : City.Trim()));
        Next = CommandFor(_ => Fetch(Number + 1, Filter, appliedCity), () => Number * 10 < total);
        Previous = CommandFor(_ => Fetch(Number - 1, Filter, appliedCity), () => Number > 1);
        Open = CommandFor(p => Shell.Current.Navigation.PushAsync(new DetailsPage(new DetailsModel(Data, (ShipmentV2)p!))));
        Create = CommandFor(_ => Shell.Current.GoToAsync("//new"));
    }

    private async Task Fetch(int page, string filter, string? city)
    {
        var status = Enum.TryParse<DeliveryStatus>(filter, out var value) ? value : (DeliveryStatus?)null;
        var result = await Data.List(page, status, city);
        if (page > 1 && result.Items.Count == 0)
            result = await Data.List(1, status, city);
        Items.Clear();
        foreach (var row in result.Items) Items.Add(row);
        (Number, Filter, appliedCity, total) = (result.Page, filter, city, result.TotalCount);
        Summary = $"{Filter} · {total} results · Page {Number}";
        Notify(nameof(Summary));
    }
}

public sealed class DetailsModel : Screen
{
    public ShipmentV2 Row { get; private set; }
    public ObservableCollection<ScanResponse> Scans { get; } = [];
    private bool history;
    public bool History { get => history; private set => SetProperty(ref history, value); }
    public RelayCommand Switch => new(p => History = p as string == "history");
    public AsyncRelayCommand BackToShipments { get; }
    public AsyncRelayCommand Edit { get; }
    public DetailsModel(IShipmentDataService service, ShipmentV2 row) : base(service)
    {
        Row = row;
        BackToShipments = CommandFor(async _ => { await Shell.Current.Navigation.PopAsync(); });
        Load = CommandFor(async _ =>
        {
            Row = await Data.Get(row.TrackingNumber);
            Notify(nameof(Row));
            Scans.Clear();
            foreach (var scan in await Data.Scans(row.TrackingNumber)) Scans.Add(scan);
        });
        Edit = CommandFor(_ => Shell.Current.Navigation.PushAsync(new FormPage(new FormModel(Data, Row))));
    }
}

public sealed class SettingsModel(IShipmentDataService service) : Screen(service)
{
    public bool Dark { get => App.Dark; set { App.Theme(value); Notify(); } }
    public RelayCommand SignOut => new(_ => App.LogOut(""));
}