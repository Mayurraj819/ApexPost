namespace ApexPost.Branch;

public partial class BottomBar : ContentView
{
    public static readonly BindableProperty ActiveRouteProperty =
        BindableProperty.Create(nameof(ActiveRoute), typeof(string), typeof(BottomBar), "");
    public string ActiveRoute
    {
        get => (string)GetValue(ActiveRouteProperty);
        set => SetValue(ActiveRouteProperty, value);
    }

    public AsyncRelayCommand Navigate { get; }
    public BottomBar()
    {
        Navigate = new(async p =>
        {
            if (p is not string route || route == ActiveRoute) return;
            try { await Shell.Current.GoToAsync("//" + route); }
            catch (Exception) { await Shell.Current.DisplayAlertAsync("Navigation", "Please try again.", "OK"); }
        }, () => BindingContext is not Screen { IsBusy: true });
        InitializeComponent();
    }
}