using Xamarin.Forms;

namespace DeviceHub.Legacy.Controls
{
    // Empty subclass; the Android custom renderer removes the underline.
    // MIGRATION POINT: custom renderer -> EntryHandler.Mapper.AppendToMapping in MAUI
    public class BorderlessEntry : Entry
    {
    }
}
