using Android.Content;
using DeviceHub.Legacy.Controls;
using DeviceHub.Legacy.Droid.Renderers;
using Xamarin.Forms;
using Xamarin.Forms.Platform.Android;

// MIGRATION POINT: [assembly: ExportRenderer] custom renderer -> handler mapper in MAUI
[assembly: ExportRenderer(typeof(BorderlessEntry), typeof(BorderlessEntryRenderer))]
namespace DeviceHub.Legacy.Droid.Renderers
{
    public class BorderlessEntryRenderer : EntryRenderer
    {
        public BorderlessEntryRenderer(Context context) : base(context)
        {
        }

        protected override void OnElementChanged(ElementChangedEventArgs<Entry> e)
        {
            base.OnElementChanged(e);

            if (Control != null)
            {
                Control.Background = null;      // remove the Android underline
                Control.SetPadding(8, 12, 8, 12);
            }
        }
    }
}
