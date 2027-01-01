using System.Collections.Generic;
using ApexPost.Courier.Migrated.Models;

namespace ApexPost.Courier.Migrated.Services
{
    public interface IDeviceStore
    {
        IList<DeviceItem> GetAll();
        void Add(DeviceItem device);
    }
}
