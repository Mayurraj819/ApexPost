using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace ApexPost.Branch;

public sealed class OfflineShipmentDataService : IShipmentDataService, IDisposable
{
    private readonly ApiShipmentDataService remote;
    private readonly IBranchRepository repository;
    private readonly TokenStorageService tokens;
    private readonly NotificationService notifications;
    private readonly SemaphoreSlim syncGate = new(1, 1);
    private CancellationTokenSource sessionCts = new();
    private bool running;
    private bool disposed;
    private int sendRequested;

    public OfflineShipmentDataService(ApiShipmentDataService remote, IBranchRepository repository,
        TokenStorageService tokens, NotificationService notifications)
    {
        this.remote = remote;
        this.repository = repository;
        this.tokens = tokens;
        this.notifications = notifications;
    }

    public bool Online => Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
    public int Waiting => repository.Outbox().Count(x => x.State == "Pending");
    public IReadOnlyList<PendingChange> Changes => repository.Outbox();
    public DateTimeOffset? LastUpdated => repository.ReadMeta<DateTimeOffset?>("shipments-updated");
    public DateTimeOffset? BranchLocationsUpdated => repository.ReadMeta<DateTimeOffset?>("branches-updated");
    public IDisposable WatchShipments(Action callback) => repository.WatchShipments(callback);
    public IDisposable WatchOutbox(Action callback) => repository.WatchOutbox(callback);
    public IDisposable WatchIntakes(Action callback) => repository.WatchIntakes(callback);

    public void Start()
    {
        if (running || disposed) return;
        running = true;
        Connectivity.Current.ConnectivityChanged += ConnectivityChanged;
        _ = ImportLegacyIntakesAsync();
        _ = SendAsync();
    }
    private async Task ImportLegacyIntakesAsync()
    {
        try
        {
            if (repository.ReadMeta<bool>("week9-intakes-imported")) return;
            repository.ImportLegacyIntakes(await IntakeStore.Read());
        }
        catch { /* Original Week 9 JSON remains untouched for recovery. */ }
    }
    private void ConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
    {
        bool online = e.NetworkAccess == NetworkAccess.Internet;
        notifications.Add(online ? "Back online" : "Offline",
            online ? "Waiting changes will be sent." : "Changes will be saved on this device.");
        if (online) _ = SendAsync();
    }
    public async Task<string> SignIn(string user, string password)
    {
        var role = await remote.SignIn(user, password);
        sessionCts.Cancel();
        sessionCts = new CancellationTokenSource();
        _ = SendAsync();
        return role;
    }
    public void Clear()
    {
        sessionCts.Cancel();
        remote.Clear();
    }
    private static ApiException Error(int status, string message) => new(message, status, null, new Dictionary<string, IEnumerable<string>>(), null);
    private static bool NetworkError(Exception ex) => ex is HttpRequestException or IOException or TaskCanceledException ||
        ex is ApiException { StatusCode: >= 500 };

    public PageResponseOfShipmentV2 CachedPage(int page, DeliveryStatus? status, string? city)
    {
        var rows = repository.Shipments().Where(x => (status is null || x.Status == status) &&
            (city is null || x.Recipient.City.Equals(city, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(x => x.TrackingNumber).ToList();
        return new PageResponseOfShipmentV2 { Page = page, PageSize = 10, TotalCount = rows.Count, Items = rows.Skip((page - 1) * 10).Take(10).ToList() };
    }

    public async Task<PageResponseOfShipmentV2> List(int page, DeliveryStatus? status, string? city)
    {
        var cached = CachedPage(page, status, city);
        if (!Online) return cached;
        try
        {
            var result = await remote.List(page, status, city);
            foreach (var item in result.Items) repository.SaveCache(item);
            repository.SaveMeta("shipments-updated", DateTimeOffset.UtcNow);
            // Reconcile queued rows with a server page rather than losing local creates.
            if (Changes.Any(x => x.Operation != "Intake")) return CachedPage(page, status, city);
            return result;
        }
        catch (Exception ex) when (NetworkError(ex)) { return cached; }
    }

    public ShipmentV2? CachedShipment(string number) => repository.Shipment(number);
    public async Task<ShipmentV2> Get(string number)
    {
        var local = repository.Shipment(number);
        if (!Online || Changes.Any(x => x.TrackingNumber == number && x.Operation != "Intake"))
            return local ?? throw Error(404, "Shipment is not cached.");
        try
        {
            var result = await remote.Get(number);
            repository.SaveCache(result);
            repository.SaveMeta("shipments-updated", DateTimeOffset.UtcNow);
            return result;
        }
        catch (Exception ex) when (local is not null && NetworkError(ex)) { return local; }
    }
    public async Task<ICollection<ScanResponse>> Scans(string number)
    {
        // Scans can contain names/locations/notes; don't retain these in the unencrypted cache.
        if (!Online) return [];
        try { return await remote.Scans(number); }
        catch (Exception ex) when (NetworkError(ex) || ex is ApiException { StatusCode: 404 }) { return []; }
    }

    private async Task<PendingChange> NewChange(string operation, string tracking, object payload, string? version = null)
    {
        var session = await tokens.ReadAsync(allowExpired: !Online) ?? throw Error(401, "Sign in again.");
        return new PendingChange(Guid.NewGuid(), session.Username, operation, tracking,
            await tokens.ProtectAsync(JsonSerializer.Serialize(payload, BranchRepository.Json)), DateTimeOffset.UtcNow, RowVersion: version);
    }
    public async Task<ShipmentV2> Save(CreateShipmentRequest input, bool edit, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (edit)
        {
            if (!Online) throw new DeviceOperationException("Editing contact details requires a connection. Status changes work offline.");
            var updated = await remote.Save(input, true, ct);
            repository.SaveCache(updated);
            return updated;
        }
        if (!TrackingRules.IsValid(input.TrackingNumber) || repository.Shipment(input.TrackingNumber) is not null)
            throw Error(409, "Tracking number already exists locally.");
        var change = await NewChange("Create", input.TrackingNumber, input);
        var row = new ShipmentV2
        {
            TrackingNumber = input.TrackingNumber, WeightKg = input.WeightKg, Status = DeliveryStatus.Created,
            Recipient = new() { Name = input.RecipientName, Phone = input.RecipientPhone, Address = input.Address, City = input.City }
        };
        repository.Queue(change, row);
        _ = SendAsync();
        return row;
    }

    public async Task<ShipmentV2> Change(string number, DeliveryStatus status)
    {
        var row = repository.Shipment(number) ?? await Get(number);
        if (Changes.Any(x => x.TrackingNumber == number && x.Operation == "Status"))
            throw new DeviceOperationException("Resolve or send the current status change first.");
        if (row.RowVersion is null && !Changes.Any(x => x.TrackingNumber == number && x.Operation == "Create" && x.State == "Pending"))
            throw new DeviceOperationException("Refresh this shipment before changing its status.");
        var change = (await NewChange("Status", number, new { status = status.ToString() }, row.RowVersion)) with { LocalStatus = status.ToString() };
        row.Status = status;
        repository.Queue(change, row);
        _ = SendAsync();
        return row;
    }
    public async Task SaveIntakeAsync(IntakeRecord record)
    {
        var change = await NewChange("Intake", record.TrackingNumber, new
        {
            record.TrackingNumber, record.Condition, record.Notes,
            Latitude = record.Fix?.Latitude, Longitude = record.Fix?.Longitude,
            Accuracy = record.Fix?.Accuracy, CapturedAt = record.ReceivedAt
        });
        // Local photo is retained on device only. Queue contains no photo path.
        repository.Queue(change, intake: record);
        _ = SendAsync();
    }
    public IReadOnlyList<IntakeRecord> IntakeRecords() => repository.Intakes();

    public async Task Delete(string number)
    {
        if (!Online || Changes.Any(x => x.TrackingNumber == number))
            throw new DeviceOperationException("Send waiting changes before deleting a shipment.");
        await remote.Delete(number);
        repository.RemoveShipment(number);
    }

    public async Task<IReadOnlyList<BranchLocation>> BranchesAsync(CancellationToken ct)
    {
        var cached = repository.ReadMeta<List<BranchLocation>>("branch-locations");
        if (cached is null)
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync("branches.json");
            cached = await JsonSerializer.DeserializeAsync<List<BranchLocation>>(stream, cancellationToken: ct) ?? [];
            repository.SaveMeta("branch-locations", cached);
            repository.SaveMeta("branches-updated", DateTimeOffset.UtcNow);
        }
        if (Online)
        {
            try
            {
                using var response = await remote.Http.GetAsync("api/branches", ct);
                if (response.IsSuccessStatusCode)
                {
                    var fresh = await response.Content.ReadFromJsonAsync<List<BranchLocation>>(BranchRepository.Json, ct);
                    if (fresh is not null) { repository.SaveMeta("branch-locations", fresh); repository.SaveMeta("branches-updated", DateTimeOffset.UtcNow); return fresh; }
                }
            }
            catch (Exception ex) when (NetworkError(ex)) { }
        }
        return cached;
    }

    public async Task ResolveAsync(PendingChange entry, bool useServer)
    {
        if (entry.State != "Conflict" || entry.ServerVersion is null)
            return;
        if (useServer || entry.LocalStatus == entry.ServerVersion.Status.ToString())
        {
            repository.Complete(entry, entry.ServerVersion);
            return;
        }
        // Changed body/If-Match is a new logical operation and needs a fresh key.
        var replacement = entry with
        {
            Id = Guid.NewGuid(), RowVersion = entry.ServerVersion.RowVersion, State = "Pending",
            Attempts = 0, LastError = "", ServerVersion = null, CreatedAt = DateTimeOffset.UtcNow
        };
        repository.ReplaceConflict(entry, replacement);
        await SendAsync();
    }

    public async Task SendAsync()
    {
        if (disposed || !Online) return;
        if (!await syncGate.WaitAsync(0))
        {
            Interlocked.Exchange(ref sendRequested, 1);
            return;
        }
        Interlocked.Exchange(ref sendRequested, 0);
        var sent = 0;
        var ct = sessionCts.Token;
        try
        {
            while (Online && !ct.IsCancellationRequested)
            {
                var session = await tokens.ReadAsync();
                if (session is null)
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (Shell.Current is not null) App.LogOut("Session expired. Sign in to continue sending.");
                    });
                    break;
                }
                var entries = Changes;
                var entry = entries.FirstOrDefault(x => x.State == "Pending" && x.Owner == session.Username &&
                    !(x.Operation == "Status" && x.RowVersion is null) &&
                    !entries.Any(predecessor => predecessor.TrackingNumber == x.TrackingNumber &&
                        predecessor.Operation == "Create" && predecessor.Id != x.Id &&
                        predecessor.State is "Failed" or "Conflict"));
                if (entry is null) break;
                var path = entry.Operation switch
                {
                    "Create" => "api/v2/shipments",
                    "Status" => $"api/v2/shipments/{Uri.EscapeDataString(entry.TrackingNumber)}/status",
                    "Intake" => "api/intakes",
                    _ => throw new InvalidOperationException("Unknown outbox operation.")
                };
                try
                {
                    using var request = new HttpRequestMessage(entry.Operation == "Status" ? HttpMethod.Patch : HttpMethod.Post, path)
                    {
                        Content = new StringContent(await tokens.UnprotectAsync(entry.Payload), Encoding.UTF8, "application/json")
                    };
                    request.Headers.Add("Idempotency-Key", entry.Id.ToString("D"));
                    request.Headers.Add("X-Device-Id", (await tokens.DeviceIdAsync()).ToString("D"));
                    if (entry.Operation == "Status") request.Headers.TryAddWithoutValidation("If-Match", $"\"{entry.RowVersion}\"");
                    using var response = await remote.Http.SendAsync(request, ct);
                    var status = (int)response.StatusCode;
                    if (response.IsSuccessStatusCode)
                    {
                        var row = entry.Operation == "Intake" ? null :
                            await response.Content.ReadFromJsonAsync<ShipmentV2>(BranchRepository.Json, ct);
                        repository.Complete(entry, row);
                        sent++;
                        continue;
                    }
                    if (response.StatusCode == HttpStatusCode.Unauthorized)
                    {
                        tokens.Clear();
                        MainThread.BeginInvokeOnMainThread(() => App.LogOut("Session expired. Sign in to continue sending."));
                        break;
                    }
                    if (status == 409)
                    {
                        ShipmentV2? current = null;
                        try
                        {
                            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
                            if (body.RootElement.TryGetProperty("current", out var version))
                                current = version.Deserialize<ShipmentV2>(BranchRepository.Json);
                        }
                        catch (JsonException) { }
                        repository.SaveChange(entry with { State = "Conflict", LastError = "Server conflict (409).", ServerVersion = current, Attempts = entry.Attempts + 1 });
                        notifications.Add("Conflict", $"Review {entry.TrackingNumber} in outbox.", entry.TrackingNumber);
                        continue;
                    }
                    if (status is >= 400 and < 500 && status != 429)
                    {
                        var reason = status switch
                        {
                            400 => "Invalid fields or missing shipment (400).",
                            403 => "This account cannot perform the operation (403).",
                            404 => "The shipment does not exist on the server (404).",
                            _ => $"Server rejected the operation ({status})."
                        };
                        repository.SaveChange(entry with { State = "Failed", LastError = reason, Attempts = entry.Attempts + 1 });
                        notifications.Add("Change failed", $"Review {entry.TrackingNumber} in outbox.", entry.TrackingNumber);
                        continue;
                    }
                    await RetryAsync(entry, status == 429 ? "Server busy." : "Temporary server error.", ct);
                }
                catch (Exception ex) when (NetworkError(ex) && !ct.IsCancellationRequested)
                {
                    await RetryAsync(entry, "Connection unavailable.", ct);
                }
                catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or DeviceOperationException)
                {
                    repository.SaveChange(entry with { State = "Failed", LastError = "Secure payload is unavailable." });
                    notifications.Add("Change failed", $"Secure data unavailable for {entry.TrackingNumber}.");
                    break;
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            // Do not log payloads, credentials or raw HTTP bodies.
            notifications.Add("Sending paused", "Open the outbox and try Send now.");
        }
        finally
        {
            syncGate.Release();
            if (sent > 0) notifications.Add("Sync complete", $"{sent} changes sent");
            if (Interlocked.Exchange(ref sendRequested, 0) != 0 && !disposed) _ = SendAsync();
        }
    }

    private async Task RetryAsync(PendingChange entry, string error, CancellationToken ct)
    {
        var attempts = entry.Attempts + 1;
        repository.SaveChange(entry with { Attempts = attempts, LastError = error });
        if (Online) await Task.Delay(TimeSpan.FromSeconds(Math.Min(300, Math.Pow(2, Math.Min(9, attempts)))), ct);
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Connectivity.Current.ConnectivityChanged -= ConnectivityChanged;
        sessionCts.Cancel();
    }
}
