namespace BuildingControl.Web.Models
{
    public sealed class ActuatorState
    {
        public string Topic { get; set; } = string.Empty;
        public bool IsOn { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTimeOffset ChangedAtUtc { get; set; }
    }
}