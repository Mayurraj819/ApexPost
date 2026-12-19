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
    private Screen? screen;

    protected override void OnBindingContextChanged()
    {
        if (screen != null) screen.PropertyChanged -= ScreenChanged;
        base.OnBindingContextChanged();
        screen = BindingContext as Screen;
        if (screen != null) screen.PropertyChanged += ScreenChanged;
        Navigate?.RaiseCanExecuteChanged();
    }

    private void ScreenChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(Screen.IsBusy))
            Navigate.RaiseCanExecuteChanged();
    }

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