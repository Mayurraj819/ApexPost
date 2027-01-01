using System;
using System.Collections.Generic;
using System.Linq;
using ApexPost.Courier.Migrated.Models;

namespace ApexPost.Courier.Migrated.Services
{
    // Simple in-memory store with fictional sample data (no database, no network).
    public class DeviceStore : IDeviceStore
    {
        private readonly List<DeviceItem> Devices = new List<DeviceItem>
        {
            new DeviceItem { Id = Guid.NewGuid().ToString(), AssetTag = "DH-1001", Name = "Zebra TC52 Scanner",  Site = "North Warehouse", Status = "Active",  BatteryPercent = 82 },
            new DeviceItem { Id = Guid.NewGuid().ToString(), AssetTag = "DH-1002", Name = "Samsung Tab Active",  Site = "North Warehouse", Status = "Repair",  BatteryPercent = 15 },
            new DeviceItem { Id = Guid.NewGuid().ToString(), AssetTag = "DH-1003", Name = "Honeywell CT40",      Site = "South Depot",     Status = "Active",  BatteryPercent = 64 },
            new DeviceItem { Id = Guid.NewGuid().ToString(), AssetTag = "DH-1004", Name = "Brother Label Printer", Site = "Head Office",   Status = "Retired", BatteryPercent = 0 }
        };

        public IList<DeviceItem> GetAll() => Devices.OrderBy(d => d.AssetTag).ToList();

        public void Add(DeviceItem device)
        {
            if (string.IsNullOrEmpty(device.Id))
                device.Id = Guid.NewGuid().ToString();
            Devices.Add(device);
        }
    }
}
