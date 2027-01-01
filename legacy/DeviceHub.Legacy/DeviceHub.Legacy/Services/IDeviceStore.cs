using System.Collections.Generic;
using DeviceHub.Legacy.Models;

namespace DeviceHub.Legacy.Services
{
    public interface IDeviceStore
    {
        IList<DeviceItem> GetAll();
        void Add(DeviceItem device);
    }
}
