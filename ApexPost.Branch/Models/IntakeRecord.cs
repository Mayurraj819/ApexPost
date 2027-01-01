namespace ApexPost.Branch;

public sealed record GpsFix(double Latitude, double Longitude, double? Accuracy, DateTimeOffset Timestamp, long ElapsedMs)
{
    public string Coordinates => $"{Latitude:F6}, {Longitude:F6}";
}
public sealed record IntakeRecord(string TrackingNumber, string Condition, string Notes, string PhotoPath, DateTimeOffset ReceivedAt, GpsFix? Fix)
{
    public DateTime LocalTime => ReceivedAt.LocalDateTime;
    public string LocationText => Fix?.Coordinates ?? "No GPS fix";
    public bool HasPhoto => !string.IsNullOrEmpty(PhotoPath);
}
