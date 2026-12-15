using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace ApexPost.Api.Services;

internal static class ShipmentTelemetry
{
    internal const string Name = "ApexPost.Shipments";
    internal static readonly ActivitySource Source = new(Name);
    private static readonly Meter Meter = new(Name);
    internal static readonly Counter<long> AcceptedScans = Meter.CreateCounter<long>("apexpost.scans.accepted");
}
