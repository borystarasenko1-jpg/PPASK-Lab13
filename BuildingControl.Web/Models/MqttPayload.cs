using System.Text.Json;

namespace BuildingControl.Web.Models
{
    public sealed class MqttPayload
    {
        public JsonElement Value { get; set; }
        public string Unit { get; set; } = string.Empty;
        public DateTimeOffset MeasuredAtUtc { get; set; }
    }
}
