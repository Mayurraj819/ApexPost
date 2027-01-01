using ApexPost.Client;
using Couchbase.Lite;
using Couchbase.Lite.Query;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ApexPost.Branch;

public sealed class CouchbaseDatabase : IDisposable
{
    private readonly Database db;
    private bool disposed;
    internal Action<Action> Dispatch { get; }
    internal Collection Shipments { get; }
    internal Collection Intakes { get; }
    internal Collection Outbox { get; }
    internal Collection Notifications { get; }
    internal Collection Meta { get; }

    public CouchbaseDatabase(string directory, Action<Action> dispatch)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        Dispatch = dispatch ?? throw new ArgumentNullException(nameof(dispatch));
        db = new Database("apexpost_branch", new DatabaseConfiguration { Directory = directory });
        Shipments = Open("shipments");
        Intakes = Open("intakes");
        Outbox = Open("outbox");
        Notifications = Open("notifications");
        Meta = Open("meta");
        foreach (var c in new[] { Shipments, Intakes, Outbox, Notifications })
        {
            c.CreateIndex("idx_trackingNumber", new ValueIndexConfiguration("trackingNumber"));
            c.CreateIndex("idx_status", new ValueIndexConfiguration("status"));
        }
    }

    private Collection Open(string name) => db.GetCollection(name) ?? db.CreateCollection(name);
    internal void Batch(Action action) => db.InBatch(action);
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        db.Dispose();
    }
}

public sealed record PendingChange(Guid Id, string Owner, string Operation, string TrackingNumber, string Payload,
    DateTimeOffset CreatedAt, int Attempts = 0, string LastError = "", string State = "Pending",
    string? RowVersion = null, ShipmentV2? ServerVersion = null, string? LocalStatus = null)
{
    public bool HasServerVersion => ServerVersion is not null;
}

public sealed record BranchNotification(string Id, string Title, string Body, string? TrackingNumber, DateTimeOffset CreatedAt, bool Read = false)
{
    public string ReadState => Read ? "Read" : "Unread";
    public string Time => CreatedAt.LocalDateTime.ToString("g");
}

public interface IBranchRepository
{
    IReadOnlyList<ShipmentV2> Shipments();
    ShipmentV2? Shipment(string tracking);
    void SaveCache(ShipmentV2 row, bool replacePending = false);
    void RemoveShipment(string tracking);
    void Queue(PendingChange change, ShipmentV2? row = null, IntakeRecord? intake = null);
    IReadOnlyList<PendingChange> Outbox();
    void SaveChange(PendingChange change);
    void Complete(PendingChange change, ShipmentV2? server);
    void ReplaceConflict(PendingChange original, PendingChange replacement);
    IReadOnlyList<IntakeRecord> Intakes();
    void ImportLegacyIntakes(IEnumerable<IntakeRecord> items);
    IReadOnlyList<BranchNotification> Notifications();
    void SaveNotification(BranchNotification item);
    void MarkNotificationRead(string id);
    void MarkNotificationsRead();
    void ClearNotifications();
    T? ReadMeta<T>(string id);
    void SaveMeta<T>(string id, T value);
    IDisposable WatchShipments(Action changed);
    IDisposable WatchOutbox(Action changed);
    IDisposable WatchNotifications(Action changed);
    IDisposable WatchIntakes(Action changed);
}

public sealed class BranchRepository(CouchbaseDatabase database) : IBranchRepository
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
    private readonly object gate = new();

    private static T? Read<T>(Collection c, string id)
    {
        var doc = c.GetDocument(id);
        var json = doc?.GetString("json");
        return json is null ? default : JsonSerializer.Deserialize<T>(json, Json);
    }
    private static List<T> All<T>(Collection c)
    {
        // SQL++ "_" refers to the default collection, not this named collection.
        // All Week 10 documents reside in explicitly named collections.
        using var query = c.CreateQuery($"SELECT `json` AS `json` FROM `_default`.`{c.Name}`");
        using var rows = query.Execute();
        return rows.Select(r => JsonSerializer.Deserialize<T>(r.GetString("json")!, Json)).OfType<T>().ToList();
    }
    private static void Save<T>(Collection c, string id, T value, string tracking = "", string state = "")
    {
        // Do not persist NSwag extension values containing unexpected data.
        var doc = new MutableDocument(id);
        doc.SetString("trackingNumber", tracking);
        doc.SetString("status", state);
        doc.SetString("json", JsonSerializer.Serialize(value, Json));
        c.Save(doc);
    }
    private static void Remove(Collection c, string id)
    {
        var doc = c.GetDocument(id);
        if (doc is not null) c.Delete(doc);
    }

    // Cache only what is necessary for offline identification, not contact data.
    private static ShipmentV2 Mask(ShipmentV2 shipment) => new()
    {
        TrackingNumber = shipment.TrackingNumber, WeightKg = shipment.WeightKg, Status = shipment.Status,
        RowVersion = shipment.RowVersion,
        Recipient = new RecipientResponse { Name = "Recipient hidden offline", Phone = "", Address = "", City = shipment.Recipient.City }
    };

    public IReadOnlyList<ShipmentV2> Shipments() { lock (gate) return All<ShipmentV2>(database.Shipments); }
    public ShipmentV2? Shipment(string tracking) { lock (gate) return Read<ShipmentV2>(database.Shipments, tracking); }
    public void SaveCache(ShipmentV2 row, bool replacePending = false)
    {
        lock (gate)
        {
            if (!replacePending && Outbox().Any(x => x.TrackingNumber == row.TrackingNumber && x.Operation != "Intake")) return;
            Save(database.Shipments, row.TrackingNumber, Mask(row), row.TrackingNumber, row.Status.ToString());
        }
    }
    public void RemoveShipment(string tracking) { lock (gate) Remove(database.Shipments, tracking); }
    public void Queue(PendingChange change, ShipmentV2? row = null, IntakeRecord? intake = null)
    {
        lock (gate)
        {
            database.Batch(() =>
            {
                if (row is not null) SaveCache(row, true);
                if (intake is not null) Save(database.Intakes, change.Id.ToString("D"), intake, intake.TrackingNumber);
                SaveChange(change);
            });
        }
    }
    public IReadOnlyList<PendingChange> Outbox() { lock (gate) return All<PendingChange>(database.Outbox).OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).ToList(); }
    public void SaveChange(PendingChange change)
    {
        lock (gate)
        {
            var masked = change with { ServerVersion = change.ServerVersion is null ? null : Mask(change.ServerVersion) };
            Save(database.Outbox, change.Id.ToString("D"), masked, change.TrackingNumber, change.State);
        }
    }
    public void Complete(PendingChange change, ShipmentV2? server)
    {
        lock (gate)
        {
            database.Batch(() =>
            {
                Remove(database.Outbox, change.Id.ToString("D"));
                if (server is not null)
                {
                    // Preserve optimistic status while a later change is still waiting.
                    if (!Outbox().Any(x => x.TrackingNumber == change.TrackingNumber && x.Operation != "Intake"))
                        SaveCache(server, true);
                    // A status queued for a newly created shipment had no row version yet.
                    foreach (var following in Outbox().Where(x => x.Owner == change.Owner && x.TrackingNumber == change.TrackingNumber &&
                                 x.Operation == "Status" && x.State == "Pending" && x.RowVersion is null))
                        SaveChange(following with { RowVersion = server.RowVersion });
                }
            });
        }
    }
    public void ReplaceConflict(PendingChange original, PendingChange replacement)
    {
        lock (gate) database.Batch(() =>
        {
            Remove(database.Outbox, original.Id.ToString("D"));
            SaveChange(replacement);
        });
    }
    public void ImportLegacyIntakes(IEnumerable<IntakeRecord> items)
    {
        lock (gate) database.Batch(() =>
        {
            if (ReadMeta<bool>("week9-intakes-imported")) return;
            foreach (var item in items) Save(database.Intakes, Guid.NewGuid().ToString("D"), item, item.TrackingNumber);
            SaveMeta("week9-intakes-imported", true);
        });
    }
    public IReadOnlyList<IntakeRecord> Intakes() { lock (gate) return All<IntakeRecord>(database.Intakes); }
    public IReadOnlyList<BranchNotification> Notifications() { lock (gate) return All<BranchNotification>(database.Notifications).OrderByDescending(x => x.CreatedAt).ToList(); }
    public void SaveNotification(BranchNotification item)
    {
        lock (gate)
        {
            if (Read<BranchNotification>(database.Notifications, item.Id) is not null) return;
            database.Batch(() =>
            {
                Save(database.Notifications, item.Id, item, item.TrackingNumber ?? "", item.ReadState);
                foreach (var old in Notifications().Skip(50)) Remove(database.Notifications, old.Id);
            });
        }
    }
    public void MarkNotificationRead(string id)
    {
        lock (gate)
        {
            var item = Read<BranchNotification>(database.Notifications, id);
            if (item is not null && !item.Read)
                Save(database.Notifications, id, item with { Read = true }, item.TrackingNumber ?? "", "Read");
        }
    }
    public void MarkNotificationsRead()
    {
        lock (gate) database.Batch(() =>
        {
            foreach (var item in Notifications().Where(x => !x.Read))
                Save(database.Notifications, item.Id, item with { Read = true }, item.TrackingNumber ?? "", "Read");
        });
    }
    public void ClearNotifications()
    {
        lock (gate) database.Batch(() =>
        {
            foreach (var item in Notifications()) Remove(database.Notifications, item.Id);
        });
    }
    public T? ReadMeta<T>(string id) { lock (gate) return Read<T>(database.Meta, id); }
    public void SaveMeta<T>(string id, T value) { lock (gate) Save(database.Meta, id, value); }
    private IDisposable Watch(Collection collection, Action callback)
    {
        var token = collection.AddChangeListener((_, _) => database.Dispatch(callback));
        return new Subscription(token);
    }
    private sealed class Subscription(ListenerToken token) : IDisposable
    {
        public void Dispose() => token.Remove();
    }
    public IDisposable WatchShipments(Action changed) => Watch(database.Shipments, changed);
    public IDisposable WatchOutbox(Action changed) => Watch(database.Outbox, changed);
    public IDisposable WatchNotifications(Action changed) => Watch(database.Notifications, changed);
    public IDisposable WatchIntakes(Action changed) => Watch(database.Intakes, changed);
}
