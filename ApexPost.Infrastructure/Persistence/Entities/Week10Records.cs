namespace ApexPost.Infrastructure.Persistence.Entities;

public sealed class IdempotencyKey
{
    public Guid Id { get; set; }
    public Guid DeviceId { get; set; }
    public string Actor { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public int StatusCode { get; set; }
    public string? ContentType { get; set; }
    public string? Location { get; set; }
    public byte[] Response { get; set; } = [];
}

public sealed class CounterIntake
{
    public Guid Id { get; set; }
    public Guid IdempotencyKey { get; set; }
    public Guid DeviceId { get; set; }
    public string TrackingNumber { get; set; } = "";
    public string Condition { get; set; } = "";
    public string Notes { get; set; } = "";
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? Accuracy { get; set; }
    public DateTimeOffset CapturedAt { get; set; }
}
