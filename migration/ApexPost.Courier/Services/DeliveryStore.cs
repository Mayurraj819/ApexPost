using System.Text.Json;
using ApexPost.Courier.Migrated.Models;

namespace ApexPost.Courier.Migrated.Services;

public interface IDeliveryStore
{
    IReadOnlyList<Delivery> GetAll();
    Delivery? Get(string trackingNumber);
    Delivery? MarkDelivered(string trackingNumber);
}

public sealed class DeliveryStore : IDeliveryStore
{
    private readonly object gate = new();
    private readonly List<Delivery> rows;

    public DeliveryStore()
    {
        using var stream = typeof(DeliveryStore).Assembly.GetManifestResourceStream("ApexPost.Courier.deliveries.json")
            ?? throw new InvalidOperationException("Embedded deliveries resource missing.");
        rows = JsonSerializer.Deserialize<List<Delivery>>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException("Embedded deliveries resource contains no list.");
    }

    public IReadOnlyList<Delivery> GetAll() { lock (gate) return rows.ToArray(); }
    public Delivery? Get(string trackingNumber) { lock (gate) return rows.Find(x => x.TrackingNumber == trackingNumber); }
    public Delivery? MarkDelivered(string trackingNumber)
    {
        lock (gate)
        {
            int index = rows.FindIndex(x => x.TrackingNumber == trackingNumber);
            if (index < 0) return null;
            return rows[index] = rows[index] with { IsDelivered = true };
        }
    }
}
