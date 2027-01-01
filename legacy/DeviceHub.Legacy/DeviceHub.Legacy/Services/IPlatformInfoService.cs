namespace DeviceHub.Legacy.Services
{
    // Implemented in each platform project and resolved with DependencyService.Get<T>()
    public interface IPlatformInfoService
    {
        string GetDeviceModel();
        string GetOsVersion();
    }
}
