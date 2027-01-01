namespace ApexPost.Courier.Migrated.Models;

// New finite training data in the brief, not a claim that the legacy archive contained deliveries.
public sealed record Delivery(string TrackingNumber, string Recipient, string Address, string Route, bool IsDelivered = false)
{
    public string Status => IsDelivered ? "Delivered" : "Waiting";
    public string Summary => $"{TrackingNumber} — {Recipient}: {Status}";
}
