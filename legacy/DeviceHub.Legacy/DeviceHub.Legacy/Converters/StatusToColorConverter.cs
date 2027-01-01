using System;
using System.Globalization;
using Xamarin.Forms;

namespace DeviceHub.Legacy.Converters
{
    public class StatusToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            switch (value as string)
            {
                case "Active":  return Color.FromHex("#2E8B57");   // MIGRATION POINT: Color.FromHex
                case "Repair":  return Color.FromHex("#E67E22");
                case "Retired": return Color.FromHex("#8A94A6");
                default:        return Color.Default;              // MIGRATION POINT: Color.Default
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
