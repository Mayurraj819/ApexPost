using System.Globalization;
using System.Text.RegularExpressions;
namespace ApexPost.Branch;
public static class TrackingRules
{
    public static bool IsValid(string? value) => Regex.IsMatch(value ?? "", @"\AAPX-[0-9]{8}\z", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    public static string Normalize(string value) => value.Trim().ToUpperInvariant();
}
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
public sealed record BranchLocation(string Name, string City, double Latitude, double Longitude);
public sealed record BranchDistance(BranchLocation Branch, double Metres);
public sealed record DispatchBagItem(string TrackingNumber, string City, double WeightKg);
public sealed class DispatchBag
{
    public List<DispatchBagItem> Items { get; } = [];
    public DateTimeOffset StartedAt { get; } = DateTimeOffset.Now;
    public DateTimeOffset? EndedAt { get; set; }
    public int DuplicatesRejected { get; set; }
    public int UnknownRejected { get; set; }
    public int Limit { get; init; } = Preferences.Default.Get("bag-limit", 20);
    public DateTime LocalStart => StartedAt.LocalDateTime;
    public DateTime? LocalEnd => EndedAt?.LocalDateTime;
}
public class RowGroup<T>(string title, IEnumerable<T> items) : ObservableCollection<T>(items)
{
    public string Title { get; } = title;
}
public sealed class BagGroup(string title, IEnumerable<DispatchBagItem> rows) : RowGroup<DispatchBagItem>(title, rows) { }
public sealed class CsvGroup(string title, IEnumerable<CsvRow> rows) : RowGroup<CsvRow>(title, rows) { }
public sealed partial class CsvRow : ObservableObject
{
    public CsvRow(int line, CreateShipmentRequest? shipment, string reason)
    {
        Line = line;
        Shipment = shipment;
        Valid = string.IsNullOrEmpty(reason);
        State = Valid ? "Ready" : "Invalid";
        ReasonText = reason;
    }

    public int Line { get; }
    public CreateShipmentRequest? Shipment { get; }
    public string TrackingNumber => Shipment?.TrackingNumber ?? "(unreadable)";
    public bool Valid { get; }
    [ObservableProperty] public partial string State { get; set; }
    [ObservableProperty] public partial string ReasonText { get; set; }
}
