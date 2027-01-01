namespace DeviceHub.Legacy.Models
{
    // NOTE: the name "Device" clashes with Xamarin.Forms.Device, so it is called DeviceItem.
    public class DeviceItem
    {
        public string Id { get; set; }
        public string AssetTag { get; set; }
        public string Name { get; set; }
        public string Site { get; set; }
        public string Status { get; set; }      // Active, Repair, Retired
        public int BatteryPercent { get; set; }

        public string Summary => $"{Site} · Battery {BatteryPercent}%";
    }
}
