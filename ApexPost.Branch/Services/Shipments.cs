global using ApexPost.Client;
global using System.Collections.ObjectModel;
namespace ApexPost.Branch;

public static class Endpoint
{
#if ANDROID && DEBUG
    public static string Address =>
        Microsoft.Maui.Devices.DeviceInfo.Current.DeviceType == Microsoft.Maui.Devices.DeviceType.Virtual
            ? "http://10.0.2.2:5278/"
            : "http://127.0.0.1:5278/";
#elif ANDROID
    public const string Address = "https://10.0.2.2:7268/";
#else
    public const string Address = "https://localhost:7268/";
#endif
}

public interface IShipmentDataService
{
    Task<string> SignIn(string user, string password);
    void Clear();
    Task<PageResponseOfShipmentV2> List(int page, DeliveryStatus? status, string? city);
    Task<ShipmentV2> Get(string number);
    Task<ICollection<ScanResponse>> Scans(string number);
    Task<ShipmentV2> Save(CreateShipmentRequest input, bool edit, CancellationToken ct = default);
    Task<ShipmentV2> Change(string number, DeliveryStatus status);
    Task Delete(string number);
}

public sealed class ApiShipmentDataService : IShipmentDataService, IDisposable
{
    internal HttpClient Http { get; }
    private readonly TokenStorageService tokens;
    private readonly ApexPostClient client;
    public ApiShipmentDataService(TokenStorageService tokens)
    {
        this.tokens = tokens;
        Http = new HttpClient(new AuthTokenHandler(tokens) { InnerHandler = new HttpClientHandler { AllowAutoRedirect = false } })
        {
            BaseAddress = new Uri(Endpoint.Address), Timeout = TimeSpan.FromSeconds(15)
        };
        client = new(Http) { ReadResponseAsString = true };
    }

    public async Task<string> SignIn(string user, string password)
    {
        Clear();
        var session = await client.LoginAsync(user, password);
        await tokens.StoreAsync(session);
        return session.Role;
    }

    public void Clear() => tokens.Clear();
    public void Dispose() => Http.Dispose();
    public Task<PageResponseOfShipmentV2> List(int page, DeliveryStatus? status, string? city)
        => client.ListShipmentsV2Async(page, 10, status, city);
    public Task<ShipmentV2> Get(string number) => client.GetShipmentV2Async(number);
    public Task<ICollection<ScanResponse>> Scans(string number) => client.ListShipmentScansV2Async(number);
    public Task Delete(string number) => client.DeleteShipmentV2Async(number);
    public Task<ShipmentV2> Change(string number, DeliveryStatus status)
        => client.ChangeShipmentStatusV2Async(number, new() { Status = status.ToString() });

    public Task<ShipmentV2> Save(CreateShipmentRequest input, bool edit, CancellationToken ct = default) =>
        edit ? client.ReplaceShipmentV2Async(input.TrackingNumber, new()
        {
            RecipientName = input.RecipientName, RecipientPhone = input.RecipientPhone,
            Address = input.Address, City = input.City, WeightKg = input.WeightKg
        }, ct) : client.CreateShipmentV2Async(input, ct);
}
