namespace ApexPost.Courier.Migrated.Models
{
    // Original DeviceHub model, retained through migration.
    public class DeviceItem
    {
        public string Id { get; set; } = string.Empty;
        public string AssetTag { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Site { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;      // Active, Repair, Retired
        public int BatteryPercent { get; set; }

        public string Summary => $"{Site} · Battery {BatteryPercent}%";
    }
}
