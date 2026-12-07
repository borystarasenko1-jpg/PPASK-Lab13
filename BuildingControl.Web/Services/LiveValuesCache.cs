using System.Collections.Concurrent;
using BuildingControl.Web.Models;

namespace BuildingControl.Web.Services
{
    public sealed class LiveValuesCache
    {
        private readonly ConcurrentDictionary<string, SensorReading> _values = new();

        public void Update(SensorReading reading)
        {
            _values[reading.Topic] = reading;
        }

        public List<SensorReading> GetAll()
        {
            return _values.Values.OrderBy(r => r.Topic).ToList();
        }
    }
}
