using BuildingControl.Web.Models;

namespace BuildingControl.Web.Services
{
    public sealed class SchemeConfigService
    {
        private readonly List<SensorView> _sensors = new()
        {
            new SensorView { Name = "Температура (TE-1)", Topic = "building/1/sensors/temperature", Unit = "°C", X = 35, Y = 120, Max = 20 },
            new SensorView { Name = "Вологість (ME-1)", Topic = "building/1/sensors/humidity", Unit = "%", X = 345, Y = 120, Max = 65 },
            new SensorView { Name = "Рух (MS-1)", Topic = "building/1/sensors/motion", Unit = "", X = 655, Y = 120, Max = 1 }
        };

        private readonly List<ActuatorView> _actuators = new()
        {
            new ActuatorView { Name = "Опалення", Topic = "building/1/actuators/heating/state", Kind = "heater", X = 170, Y = 212 },
            new ActuatorView { Name = "Вентиляція", Topic = "building/1/actuators/ventilation/state", Kind = "fan", X = 470, Y = 212 },
            new ActuatorView { Name = "Освітлення", Topic = "building/1/actuators/lighting/state", Kind = "light", X = 560, Y = 290 }
        };

        public IReadOnlyList<ActuatorView> GetActuators()
        {
            return _actuators;
        }

        public bool UpdateMax(string topic, int max)
        {
            foreach (SensorView sensor in _sensors)
            {
                if (sensor.Topic == topic)
                {
                    sensor.Max = max;
                    return true;
                }
            }
            return false;
        }

        public IReadOnlyList<SensorView> GetSensors()
        {
            return _sensors;
        }
    }
}
