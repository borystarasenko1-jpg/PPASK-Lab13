namespace BuildingControl.Web.Models
{
    public sealed class ActuatorView
    {
        public string Name { get; set; } = string.Empty;
        public string Topic { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;   // heater, fan або light
        public int X { get; set; }
        public int Y { get; set; }
    }
}