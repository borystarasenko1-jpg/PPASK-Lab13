using System;
using System.Globalization;
using BuildingControl.Components.Controls;

namespace BuildingControl
{
    // Правило спрацювання: зв'язує датчик, механізм і MQTT-топік
    public sealed class ActuatorConfiguration
    {
        public string Name { get; }
        public IActuator Actuator { get; }
        public string SensorName { get; }
        public Func<double> ReadSensor { get; }
        public string Topic { get; }
        public string Unit { get; }

        // Рівні вмикання й вимикання. Різниця між ними — гістерезис
        public double OnLevel { get; }
        public double OffLevel { get; }

        // true — вмикати, коли значення ВИЩЕ за OnLevel; false — коли НИЖЧЕ
        public bool OnWhenAbove { get; }

        // Останній стан, опублікований у MQTT
        public bool? PublishedState { get; set; }

        // Власні тексти причин для двійкових датчиків (наприклад, руху)
        public string OnReason { get; }
        public string OffReason { get; }

        public ActuatorConfiguration(string name, IActuator actuator, string sensorName,
            Func<double> readSensor, string topic, string unit,
            double onLevel, double offLevel, bool onWhenAbove,
            string onReason = null, string offReason = null)
        {
            Name = name;
            Actuator = actuator;
            SensorName = sensorName;
            ReadSensor = readSensor;
            Topic = topic;
            Unit = unit;
            OnLevel = onLevel;
            OffLevel = offLevel;
            OnWhenAbove = onWhenAbove;
            OnReason = onReason;
            OffReason = offReason;
        }

        // Повертає причину, якщо стан механізму змінився, інакше null
        public string Evaluate()
        {
            double value = ReadSensor();
            string shown = value.ToString("0.0", CultureInfo.InvariantCulture);

            if (!Actuator.IsOn && ShouldTurnOn(value))
            {
                Actuator.TurnOn();
                if (OnReason != null)
                {
                    return OnReason;
                }
                return string.Format(CultureInfo.InvariantCulture, "{0} = {1} {2}, {3} {4}",
                    SensorName, shown, Unit, OnWhenAbove ? "above" : "below", OnLevel);
            }

            if (Actuator.IsOn && ShouldTurnOff(value))
            {
                Actuator.TurnOff();
                if (OffReason != null)
                {
                    return OffReason;
                }
                return string.Format(CultureInfo.InvariantCulture, "{0} = {1} {2}, normal ({3})",
                    SensorName, shown, Unit, OffLevel);
            }

            return null;
        }

        private bool ShouldTurnOn(double value)
        {
            return OnWhenAbove ? value >= OnLevel : value <= OnLevel;
        }

        private bool ShouldTurnOff(double value)
        {
            return OnWhenAbove ? value <= OffLevel : value >= OffLevel;
        }
    }
}