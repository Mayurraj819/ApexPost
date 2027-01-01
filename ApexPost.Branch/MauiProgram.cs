using Microsoft.Maui.Handlers;
using Microsoft.Extensions.DependencyInjection;
using CommunityToolkit.Maui;
using Microsoft.Maui.LifecycleEvents;
#if ANDROID && FIREBASE_CONFIGURED
using Plugin.Firebase.Core.Platforms.Android;
#endif
using ZXing.Net.Maui.Controls;
namespace ApexPost.Branch;

public static class MauiProgram
{
#if ANDROID && FIREBASE_CONFIGURED
    private static bool firebaseInitialized;
#endif
    public static MauiApp CreateMauiApp()
    {
        EntryHandler.Mapper.AppendToMapping("BranchEntry", (handler, _) =>
        {
#if ANDROID
            handler.PlatformView.SetPadding(24, 12, 24, 12);
#elif WINDOWS
            handler.PlatformView.CornerRadius = new Microsoft.UI.Xaml.CornerRadius(8);
#endif
        });
        ButtonHandler.Mapper.AppendToMapping("BranchAction", (handler, _) =>
        {
#if ANDROID
            handler.PlatformView.SetAllCaps(false);
#elif WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(1);
#endif
        });
        EditorHandler.Mapper.AppendToMapping("IntakeNotes", (handler, view) =>
        {
            if (view is not IntakeNotesEditor) return;
#if ANDROID
            handler.PlatformView.SetPadding(20, 12, 20, 12);
#elif WINDOWS
            handler.PlatformView.CornerRadius = new Microsoft.UI.Xaml.CornerRadius(8);
#endif
        });
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>().UseMauiCommunityToolkit().UseBarcodeReader();
#if ANDROID && FIREBASE_CONFIGURED
        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android => android.OnCreate((activity, _) =>
        {
            if (firebaseInitialized) return;
            CrossFirebase.Initialize(activity, () => Platform.CurrentActivity!);
            firebaseInitialized = true;
            App.Push.PlatformReady(activity);
        })));
#endif
        builder.Services.AddSingleton<TokenStorageService>();
        builder.Services.AddSingleton(_ => new CouchbaseDatabase(FileSystem.AppDataDirectory, MainThread.BeginInvokeOnMainThread));
        builder.Services.AddSingleton<IBranchRepository, BranchRepository>();
        builder.Services.AddSingleton<NotificationService>();
        builder.Services.AddSingleton<FirebasePushService>();
        builder.Services.AddSingleton<ApiShipmentDataService>();
        builder.Services.AddSingleton<OfflineShipmentDataService>();
        builder.Services.AddSingleton<IShipmentDataService>(s => s.GetRequiredService<OfflineShipmentDataService>());
        return builder.Build();
    }
}
