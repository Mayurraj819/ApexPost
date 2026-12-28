using ZXing.Net.Maui.Controls;

namespace ApexPost.Branch;
public partial class LabelPage : ContentPage
{
    public LabelModel Model { get; }
    public LabelPage()
    {
        Model = new(App.Service);
        InitializeComponent();
        BindingContext = Model;

#if WINDOWS
        // ZXing 0.7.4 can overflow its Code128 bitmap when connecting before layout.
        LinearCode.SizeChanged += BindAfterArrange;
        LinearCode.Loaded += BindAfterArrange;
        LinearCode.HandlerChanging += (_, _) =>
        {
            LinearCode.RemoveBinding(BarcodeGeneratorView.ValueProperty);
            LinearCode.ClearValue(BarcodeGeneratorView.ValueProperty);
        };
#else
        BindLinearCode();
#endif
    }

#if WINDOWS
    // The Windows renderer reserves 16 rows for Code128 text.
    private void BindAfterArrange(object? sender, EventArgs e)
    {
        // ZXing records the arranged size after MAUI raises SizeChanged.
        LinearCode.Dispatcher.Dispatch(() =>
        {
            if (LinearCode.IsLoaded && LinearCode.Width > 0 && LinearCode.Height >= 16 &&
                !LinearCode.IsSet(BarcodeGeneratorView.ValueProperty))
                BindLinearCode();
        });
    }
#endif

    private void BindLinearCode() =>
        LinearCode.SetBinding(BarcodeGeneratorView.ValueProperty,
            static (LabelModel model) => model.TrackingNumber);
}
