using System.Globalization;
using System.Text.Json;
using BuildingControl.Web.Models;
using BuildingControl.Web.Services;

namespace BuildingControl.Web.Notifications
{
    public class AlarmMonitor
    {
        private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);
        private static readonly CultureInfo Culture = new CultureInfo("uk-UA");

        private readonly SchemeConfigService _scheme;
        private readonly NotificationService _notifications;
        private readonly Dictionary<string, AlarmState> _states =
            new Dictionary<string, AlarmState>();
        private readonly object _lock = new object();

        public AlarmMonitor(SchemeConfigService scheme,
            NotificationService notifications)
        {
            _scheme = scheme;
            _notifications = notifications;
        }

        public async Task CheckAsync(SensorReading reading)
        {
            SensorView? sensor = FindSensor(reading.Topic);
            if (sensor == null)
            {
                return;
            }

            double value = ToDouble(reading.Value);
            string? message = null;

            lock (_lock)
            {
                AlarmState state = GetState(reading.Topic);
                bool exceeded = value > sensor.Max;
                string time = DateTime.Now.ToString("HH:mm:ss");

                if (exceeded)
                {
                    state.Active = true;
                    DateTime now = DateTime.UtcNow;

                    if (!state.AlarmSent && now - state.LastAlarmSentUtc >= Cooldown)
                    {
                        state.AlarmSent = true;
                        state.LastAlarmSentUtc = now;
                        message = "АВАРІЯ " + time + "\n" + Describe(sensor, reading, value);
                    }
                }
                else if (state.Active)
                {
                    state.Active = false;

                    if (state.AlarmSent)
                    {
                        state.AlarmSent = false;
                        message = "НОРМА " + time + "\n" + Describe(sensor, reading, value);
                    }
                }
            }

            // Відправка поза lock: у lock не можна писати await
            if (message != null)
            {
                await _notifications.SendAsync(message);
            }
        }

        private static string Describe(SensorView sensor, SensorReading reading, double value)
        {
            string shown = reading.Value.ValueKind == JsonValueKind.True || reading.Value.ValueKind == JsonValueKind.False
                ? (value > 0 ? "рух є" : "руху немає")
                : value.ToString("F1", Culture) + " " + reading.Unit;
            return sensor.Name + ": " + shown + " (поріг " + sensor.Max + ")";
        }

        // У кеші Value має тип JsonElement: число (температура, вологість) або true/false (рух)
        private static double ToDouble(JsonElement value)
        {
            return value.ValueKind switch
            {
                JsonValueKind.Number => value.GetDouble(),
                JsonValueKind.True => 1,
                _ => 0
            };
        }

        private SensorView? FindSensor(string topic)
        {
            foreach (SensorView sensor in _scheme.GetSensors())
            {
                if (sensor.Topic == topic)
                {
                    return sensor;
                }
            }

            return null;
        }

        private AlarmState GetState(string topic)
        {
            if (!_states.ContainsKey(topic))
            {
                _states[topic] = new AlarmState();
            }

            return _states[topic];
        }

        private class AlarmState
        {
            public bool Active { get; set; }

            public bool AlarmSent { get; set; }

            public DateTime LastAlarmSentUtc { get; set; } = DateTime.MinValue;
        }
    }
}
