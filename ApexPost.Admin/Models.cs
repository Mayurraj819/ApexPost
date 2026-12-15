using System.ComponentModel.DataAnnotations;

namespace ApexPost.Admin;

public sealed record AdminSession(DateTimeOffset ExpiresAtUtc);
public sealed record ShipmentPage(Shipment[] Items, int Page, int PageSize, int TotalCount);
public sealed record Shipment(string TrackingNumber, decimal WeightKg, Recipient Recipient, string Status);
public sealed record Recipient(string Name, string Phone, string Address, string City);
public sealed record Scan(string ScanType, string CourierId, string Location, DateTimeOffset ScannedAtUtc, string Notes);

public sealed class ShipmentInput
{
    public string TrackingNumber { get; set; } = "";
    public decimal WeightKg { get; set; }
    [Required] public string RecipientName { get; set; } = "";
    [Required] public string RecipientPhone { get; set; } = "";
    [Required] public string Address { get; set; } = "";
    [Required] public string City { get; set; } = "";
}
