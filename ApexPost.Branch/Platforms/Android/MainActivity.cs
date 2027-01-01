using Android.App;
using Android.Content.PM;
using Android.Runtime;
using Android.Content;
using Android.OS;
#if FIREBASE_CONFIGURED
using Plugin.Firebase.CloudMessaging;
#endif

namespace ApexPost.Branch;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation |
        ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
#if FIREBASE_CONFIGURED
        if (savedInstanceState is null && Intent is not null)
            FirebaseCloudMessagingImplementation.OnNewIntent(Intent);
#endif
    }
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
#if FIREBASE_CONFIGURED
        if (intent is not null) FirebaseCloudMessagingImplementation.OnNewIntent(intent);
#endif
    }
}

[Application]
public class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp()
    {
        Couchbase.Lite.Support.Droid.Activate(this);
        return MauiProgram.CreateMauiApp();
    }
    public override void OnTerminate()
    {
        if (Microsoft.Maui.Controls.Application.Current is App app) app.Shutdown();
        base.OnTerminate();
    }
}