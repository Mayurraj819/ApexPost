namespace ApexPost.Branch;
public static class Routes
{
    public static string WithTracking(string route, string tracking) => $"{route}?trackingNumber={Uri.EscapeDataString(tracking)}";
    public static string Read(IDictionary<string, object> query, string name, string fallback = "") =>
        query.TryGetValue(name, out var value) && value is string text ? Uri.UnescapeDataString(text) : fallback;
}
