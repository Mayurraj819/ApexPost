using System.Diagnostics;
using System.Text.Json;
namespace ApexPost.Branch;

public static class DevicePermissions
{
    public static async Task<string?> Request<T>() where T : Permissions.BasePermission, new()
    {
        var key = "permission-requested-" + typeof(T).Name;
        try
        {
            if (await Permissions.CheckStatusAsync<T>() == PermissionStatus.Granted) return null;
            var previouslyAsked = Preferences.Default.Get(key, false);
            var result = await Permissions.RequestAsync<T>();
            Preferences.Default.Set(key, true);
            if (result == PermissionStatus.Granted) return null;
            var permanentlyDenied = DeviceInfo.Platform == DevicePlatform.Android && previouslyAsked && !Permissions.ShouldShowRationale<T>();
            return permanentlyDenied ? "Permission permanently denied (or restricted). Open settings to enable it."
                : "Permission denied. Try again or Open settings to enable it.";
        }
        catch (Exception ex) when (ex is FeatureNotSupportedException or PermissionException or NotImplementedException)
        { return "This permission is not available on this device. Open settings if supported."; }
    }
}
public static class DeviceLocation
{
    public static async Task<GpsFix> Get(string accuracy, CancellationToken ct)
    {
        var error = await DevicePermissions.Request<Permissions.LocationWhenInUse>();
        if (error is not null) throw new DeviceOperationException(error);
        var watch = Stopwatch.StartNew();
        try
        {
            var request = new GeolocationRequest(accuracy == "High" ? GeolocationAccuracy.High : GeolocationAccuracy.Medium, TimeSpan.FromSeconds(20));
            var location = await Geolocation.Default.GetLocationAsync(request, ct);
            if (location is null) throw new DeviceOperationException("No current GPS fix. Enable location and try again.");
            return new(location.Latitude, location.Longitude, location.Accuracy, location.Timestamp, watch.ElapsedMilliseconds);
        }
        catch (FeatureNotEnabledException) { throw new DeviceOperationException("Location is disabled. Open settings and enable it."); }
        catch (FeatureNotSupportedException) { throw new DeviceOperationException("Location is not available on this device."); }
        catch (PermissionException) { throw new DeviceOperationException("Location permission denied. Open settings."); }
    }
}
public sealed class DeviceOperationException(string message) : Exception(message) { }
public sealed record PhotoResult(string Path, long OriginalBytes, long StoredBytes);
public static class ParcelCamera
{
    public static async Task<PhotoResult?> Capture(bool reduced)
    {
#if ANDROID
        var error = await DevicePermissions.Request<Permissions.Camera>();
        if (error is not null) throw new DeviceOperationException(error);
        if (!MediaPicker.Default.IsCaptureSupported) throw new DeviceOperationException("Camera not available on this device.");
        var file = await MediaPicker.Default.CapturePhotoAsync();
#else
        // Windows fallback is an explicit file picker, not a claim of a camera capture.
        var photos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 });
        var file = photos.FirstOrDefault();
#endif
        if (file is null) return null;
        var dir = Path.Combine(FileSystem.AppDataDirectory, "intake-photos"); Directory.CreateDirectory(dir);
        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension)) extension = ".jpg";
        var original = Path.Combine(dir, Guid.NewGuid().ToString("N") + extension);
        try
        {
            await using (var source = await file.OpenReadAsync())
            await using (var target = File.Create(original)) await source.CopyToAsync(target);
            var originalBytes = new FileInfo(original).Length;
#if ANDROID
            if (reduced)
            {
                using var bitmap = Android.Graphics.BitmapFactory.DecodeFile(original);
                if (bitmap is not null)
                {
                    var ratio = Math.Min(1.0, 1600.0 / Math.Max(bitmap.Width, bitmap.Height));
                    using var scaled = Android.Graphics.Bitmap.CreateScaledBitmap(bitmap, Math.Max(1, (int)(bitmap.Width * ratio)), Math.Max(1, (int)(bitmap.Height * ratio)), true);
                    var resized = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".jpg");
                    try
                    {
                        using (var output = File.Create(resized))
                        {
                            if (!scaled.Compress(Android.Graphics.Bitmap.CompressFormat.Jpeg!, 80, output))
                                throw new IOException("Image compression failed.");
                        }
                        if (new FileInfo(resized).Length < originalBytes)
                        { File.Delete(original); return new(resized, originalBytes, new FileInfo(resized).Length); }
                    }
                    finally { if (File.Exists(original) && File.Exists(resized)) File.Delete(resized); }
                }
            }
#endif
            return new(original, originalBytes, originalBytes);
        }
        catch { if (File.Exists(original)) File.Delete(original); throw; }
    }
    public static void Remove(string path) { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); }
}
public static class IntakeStore
{
    private static readonly SemaphoreSlim Gate = new(1,1);
    private static string PathName => Path.Combine(FileSystem.AppDataDirectory, "intake.json");
    private static async Task<List<IntakeRecord>> ReadCore()
    {
        if (!File.Exists(PathName)) return [];
        await using var stream = File.OpenRead(PathName);
        return await JsonSerializer.DeserializeAsync<List<IntakeRecord>>(stream) ?? [];
    }
    public static async Task<List<IntakeRecord>> Read()
    {
        await Gate.WaitAsync(); try { return await ReadCore(); } finally { Gate.Release(); }
    }
    public static async Task Add(IntakeRecord record)
    {
        await Gate.WaitAsync();
        var temp = PathName + ".tmp";
        try
        {
            var rows = await ReadCore(); rows.Add(record);
            await using (var stream = File.Create(temp)) await JsonSerializer.SerializeAsync(stream, rows);
            File.Move(temp, PathName, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); Gate.Release(); }
    }
}
