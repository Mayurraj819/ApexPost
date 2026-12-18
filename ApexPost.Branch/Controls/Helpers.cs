using System.Globalization;
using Microsoft.Maui.Controls.Xaml;
namespace ApexPost.Branch;

[Microsoft.Maui.Controls.ContentProperty(nameof(Text))]
public sealed class RequiredExtension : IMarkupExtension<string>
{
    public string Text { get; set; } = "";
    public string ProvideValue(IServiceProvider provider) => Text + " *";
    object IMarkupExtension.ProvideValue(IServiceProvider provider) => ProvideValue(provider);
}

public sealed class BadgeColor : IValueConverter
{
    public object Convert(object? value, Type target, object? parameter, CultureInfo culture) =>
        Color.FromArgb(value switch
        {
            DeliveryStatus.Delivered => "#08705F",
            DeliveryStatus.Failed => "#AA362C",
            DeliveryStatus.InTransit => "#245599",
            DeliveryStatus.OutForDelivery => "#894500",
            DeliveryStatus.PickedUp => "#654099",
            _ => "#495B68"
        });
    public object ConvertBack(object? value, Type target, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class LoadOnShow : Behavior<ContentPage>
{
    protected override void OnAttachedTo(ContentPage page) => page.Appearing += Load;
    protected override void OnDetachingFrom(ContentPage page) => page.Appearing -= Load;
    private static void Load(object? sender, EventArgs args)
    {
        if (sender is ContentPage { BindingContext: Screen model }) model.Load?.Execute(null);
    }
}