using DeviceHub.Legacy.Droid.Services;
using DeviceHub.Legacy.Services;

// MIGRATION POINT: [assembly: Dependency] registration -> builder.Services.AddSingleton in MAUI
[assembly: Xamarin.Forms.Dependency(typeof(PlatformInfoService))]
namespace DeviceHub.Legacy.Droid.Services
{
    public class PlatformInfoService : IPlatformInfoService
    {
        public string GetDeviceModel()
            => $"{Android.OS.Build.Manufacturer} {Android.OS.Build.Model}";

        public string GetOsVersion()
            => Android.OS.Build.VERSION.Release;
    }
}
