using ApexPost.Courier.Migrated.Services;

namespace ApexPost.Courier.Migrated;

public partial class App : Application
{
    private readonly Func<AppShell> createShell;
    public App(Func<AppShell> createShell, IAppSettings settings)
    {
        InitializeComponent();
        this.createShell = createShell;
        settings.RecordLaunch();
    }
    protected override Window CreateWindow(IActivationState? activationState) => new(createShell());
}
