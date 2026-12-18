using Microsoft.Maui.Handlers;
namespace ApexPost.Branch;

public static class MauiProgram
{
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
        return MauiApp.CreateBuilder().UseMauiApp<App>().Build();
    }
}