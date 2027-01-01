namespace ApexPost.Courier.Migrated.Services
{
    // Injected platform information abstraction from the supplied source.
    public interface IPlatformInfoService
    {
        string GetDeviceModel();
        string GetOsVersion();
    }
}
