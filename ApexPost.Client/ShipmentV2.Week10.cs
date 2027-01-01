using System.Text.Json.Serialization;

namespace ApexPost.Client;

public partial class ShipmentV2
{
    [JsonPropertyName("rowVersion")]
    public string? RowVersion { get; set; }
}
