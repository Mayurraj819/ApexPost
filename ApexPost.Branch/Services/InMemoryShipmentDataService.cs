namespace ApexPost.Branch;

public sealed class InMemoryShipmentDataService : IShipmentDataService
{
    private readonly List<ShipmentV2> rows = Enumerable.Range(1, 24).Select(i => new ShipmentV2
    {
        TrackingNumber = $"APX-{i:00000000}", WeightKg = i / 2d, Status = (DeliveryStatus)(i % 6),
        Recipient = new() { Name = $"Sample {i}", City = i % 2 == 0 ? "Pune" : "Mumbai",
            Phone = "9000000000", Address = "12 Sample Road" }
    }).ToList();

    public Task<string> SignIn(string user, string password) => Task.FromResult("Sample");
    public void Clear() { }
    public Task<PageResponseOfShipmentV2> List(int page, DeliveryStatus? status, string? city)
    {
        var match = rows.Where(x => (status == null || x.Status == status) &&
            (city == null || x.Recipient.City.Equals(city, StringComparison.OrdinalIgnoreCase))).ToList();
        return Task.FromResult(new PageResponseOfShipmentV2 { Page = page, PageSize = 10,
            TotalCount = match.Count, Items = match.Skip((page - 1) * 10).Take(10).ToList() });
    }

    private static ApiException Error(int code) => new("Sample", code, null, new Dictionary<string,IEnumerable<string>>(), null);
    public Task<ShipmentV2> Get(string number) => Task.FromResult(rows.Find(x => x.TrackingNumber == number) ?? throw Error(404));
    public Task<ICollection<ScanResponse>> Scans(string number) =>
        Task.FromResult<ICollection<ScanResponse>>([new ScanResponse { Id = "sample", TrackingNumber = number,
            ScanType = "Accepted", Location = "Pune", CourierId = "Sample", ScannedAtUtc = DateTimeOffset.UtcNow }]);

    public async Task<ShipmentV2> Save(CreateShipmentRequest input, bool edit, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!edit && rows.Any(x => x.TrackingNumber == input.TrackingNumber)) throw Error(409);
        var row = edit ? await Get(input.TrackingNumber) : new ShipmentV2 { TrackingNumber = input.TrackingNumber };
        row.WeightKg = input.WeightKg;
        row.Recipient = new() { Name = input.RecipientName, Phone = input.RecipientPhone, City = input.City, Address = input.Address };
        if (!edit) rows.Insert(0, row);
        return row;
    }
    public async Task<ShipmentV2> Change(string number, DeliveryStatus status)
    {
        var row = await Get(number);
        row.Status = status;
        return row;
    }
    public async Task Delete(string number) => rows.Remove(await Get(number));
}
