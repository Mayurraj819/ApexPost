using ApexPost.Courier.Migrated.Models;

namespace ApexPost.Courier.Migrated.ViewModels;
public sealed record DeviceAddedMessage(DeviceItem Device);
public sealed record DeliveryChangedMessage(string TrackingNumber);
