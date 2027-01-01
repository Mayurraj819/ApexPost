using System.Globalization;

namespace ApexPost.Courier.Migrated.Converters;

public sealed class StatusToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => (value as string) switch
    {
        "Active" or "Delivered" => Color.FromArgb("#2E8B57"),
        "Repair" => Color.FromArgb("#E67E22"),
        "Retired" => Color.FromArgb("#8A94A6"),
        _ => Color.FromArgb("#56657A")
    };
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
