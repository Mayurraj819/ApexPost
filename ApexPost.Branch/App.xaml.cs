namespace ApexPost.Branch;

public partial class App : Application
{
    private static readonly IShipmentDataService Service = new ApiShipmentDataService();
    private static Window root = null!;
    public static int Generation { get; private set; }
    public static bool Dark { get; private set; }
    public App()
    {
        InitializeComponent();
        Theme(false);
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        root = new Window(new LoginPage(new LoginModel(Service, "")));

    public static void Enter(string user) => root.Page = new AppShell(Service, user);
    public static void LogOut(string message)
    {
        Generation++;
        Service.Clear();
        root.Page = new LoginPage(new LoginModel(Service, message));
    }

    public static void Theme(bool dark)
    {
        Dark = dark;
        Current!.UserAppTheme = dark ? AppTheme.Dark : AppTheme.Light;
        var colors = Current.Resources;
        colors["CanvasColor"] = Color.FromArgb(dark ? "#101D26" : "#F1F6F6");
        colors["Panel"] = Color.FromArgb(dark ? "#20313F" : "#FFFFFF");
        colors["Ink"] = Color.FromArgb(dark ? "#F0FAFA" : "#142D38");
        colors["Muted"] = Color.FromArgb(dark ? "#B1CBD0" : "#46616D");
        colors["Danger"] = Color.FromArgb(dark ? "#FFB8AC" : "#AA2B24");
    }
}