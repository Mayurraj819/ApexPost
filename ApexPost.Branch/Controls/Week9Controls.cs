using System.Globalization;
namespace ApexPost.Branch;
public sealed class PhotoPathConverter : IValueConverter
{
    public object Convert(object? value,Type target,object? parameter,CultureInfo culture) =>
        value is string path && File.Exists(path) ? ImageSource.FromFile(path) : ImageSource.FromFile("parcel.png");
    public object ConvertBack(object? value,Type target,object? parameter,CultureInfo culture)=>throw new NotSupportedException();
}
public sealed class CoordinatesConverter : IValueConverter
{
    public object Convert(object? value,Type target,object? parameter,CultureInfo culture)=>value is GpsFix f
        ? $"{Math.Abs(f.Latitude):F4}° {(f.Latitude>=0?"N":"S")}, {Math.Abs(f.Longitude):F4}° {(f.Longitude>=0?"E":"W")}" : "No coordinates";
    public object ConvertBack(object? value,Type target,object? parameter,CultureInfo culture)=>throw new NotSupportedException();
}
public sealed class DistanceConverter : IValueConverter
{
    public object Convert(object? value,Type target,object? parameter,CultureInfo culture)=>value is double metres
        ? metres<1000?$"{metres:F0} m":$"{metres/1000:F2} km":"—";
    public object ConvertBack(object? value,Type target,object? parameter,CultureInfo culture)=>throw new NotSupportedException();
}
public sealed class CsvStateConverter : IValueConverter
{
    public object Convert(object? value,Type target,object? parameter,CultureInfo culture)=>(value as string) switch
    { "Created"=>Colors.SeaGreen,"Ready"=>Colors.SteelBlue,"Importing"=>Colors.DarkOrange,_=>Colors.IndianRed };
    public object ConvertBack(object? value,Type target,object? parameter,CultureInfo culture)=>throw new NotSupportedException();
}
public sealed class TrackingNumberBehavior : Behavior<Entry>
{
    protected override void OnAttachedTo(Entry entry) { base.OnAttachedTo(entry); entry.TextChanged+=Changed; Validate(entry); }
    protected override void OnDetachingFrom(Entry entry) { entry.TextChanged-=Changed; base.OnDetachingFrom(entry); }
    private static void Changed(object? sender,TextChangedEventArgs e)
    {
        if(sender is not Entry entry) return;
        var upper=(e.NewTextValue??"").ToUpperInvariant();
        if(upper.Length>12) upper=upper[..12];
        if(entry.Text!=upper) entry.Text=upper;
        Validate(entry);
    }
    private static void Validate(Entry entry)
    {
        if (TrackingRules.IsValid(entry.Text)) entry.SetDynamicResource(Entry.TextColorProperty,"Ink");
        else entry.TextColor=Colors.IndianRed;
    }
}
public sealed class NumericRangeBehavior : Behavior<Entry>
{
    protected override void OnAttachedTo(Entry entry) { base.OnAttachedTo(entry); entry.TextChanged+=Changed; }
    protected override void OnDetachingFrom(Entry entry) { entry.TextChanged-=Changed; base.OnDetachingFrom(entry); }
    private static void Changed(object? sender,TextChangedEventArgs e)
    {
        if (sender is not Entry entry) return;
        if (double.TryParse(entry.Text,out var v) && v>=.1 && v<=70) entry.SetDynamicResource(Entry.TextColorProperty,"Ink");
        else entry.TextColor=Colors.IndianRed;
    }
}
public sealed class IntakeNotesEditor : Editor { }
