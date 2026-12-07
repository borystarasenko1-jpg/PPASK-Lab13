namespace BuildingControl.Web.Models
{
    public sealed class SensorView
    {
        public string Name { get; set; } = string.Empty;
        public string Topic { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public int X { get; set; }
        public int Y { get; set; }
        public int Max { get; set; }
    }
}
