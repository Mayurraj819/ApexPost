namespace ApexPost.Branch;
public partial class App : Application
{
    internal static readonly IShipmentDataService Service = new ApiShipmentDataService();
    private static Window root = null!;
    public static int Generation { get; private set; }
    public static string ThemeMode => Preferences.Default.Get("theme-mode","System");
    public App()
    {
        InitializeComponent();
        RequestedThemeChanged += (_,_)=>ApplyPalette();
        Theme(ThemeMode);
    }
    protected override Window CreateWindow(IActivationState? activationState) => root = new Window(new LoginPage());
    public static void Enter(string user) => root.Page = new AppShell(user);
    public static void LogOut(string message)
    {
        Generation++; Service.Clear(); root.Page = new LoginPage(message);
    }
    public static void Theme(string mode)
    {
        if (mode is not ("Light" or "Dark" or "System")) mode = "System";
        Preferences.Default.Set("theme-mode", mode);
        Current!.UserAppTheme = mode switch { "Dark"=>AppTheme.Dark,"Light"=>AppTheme.Light,_=>AppTheme.Unspecified };
        ((App)Current).ApplyPalette();
    }
    private void ApplyPalette()
    {
        var dark = (UserAppTheme == AppTheme.Unspecified ? RequestedTheme : UserAppTheme) == AppTheme.Dark;
        ResourceDictionary palette = dark ? new DarkTheme() : new LightTheme();
        foreach(var key in palette.Keys) Resources[key]=palette[key];
    }
}
