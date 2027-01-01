using DeviceHub.Legacy.Services;
using DeviceHub.Legacy.Views;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;

[assembly: XamlCompilation(XamlCompilationOptions.Compile)]

namespace DeviceHub.Legacy
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            // MIGRATION POINT: DependencyService registration (-> builder.Services in MauiProgram)
            DependencyService.Register<IDeviceStore, DeviceStore>();

            // MIGRATION POINT: MainPage setter (-> CreateWindow / AppShell in .NET MAUI)
            MainPage = new NavigationPage(new DeviceListPage())
            {
                BarBackgroundColor = Color.FromHex("#1E5AA8"),   // MIGRATION POINT: Color.FromHex
                BarTextColor = Color.White
            };
        }

        protected override void OnStart()
        {
            // MIGRATION POINT: Application.Current.Properties (removed in MAUI -> Preferences)
            int count = 0;
            if (Properties.ContainsKey("LaunchCount"))
                count = (int)Properties["LaunchCount"];
            Properties["LaunchCount"] = count + 1;
        }

        protected override void OnSleep() { }

        protected override void OnResume() { }
    }
}
