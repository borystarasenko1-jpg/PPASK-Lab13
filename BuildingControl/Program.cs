using System;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using BuildingControl.Components.Controls;
using BuildingControl.Components.Sensors;
using MQTTnet;
using MQTTnet.Protocol;

namespace BuildingControl
{
    internal static class Program
    {
        private static async Task Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            var temperature = new TemperatureSensor();
            var humidity = new HumiditySensor();
            var motion = new MotionSensor();
            var heating = new Device("Опалення");
            var ventilation = new Device("Вентиляція");
            var lighting = new Device("Освітлення");
            ActuatorConfiguration[] actuators =
            [
                // Опалення: вмикається при температурі ≤ 19 °C, вимикається при ≥ 23 °C
                new ActuatorConfiguration("Heating", heating, "Temperature", () => temperature.Value,
                    "building/1/actuators/heating/state", "°C", onLevel: 19, offLevel: 23, onWhenAbove: false),
                // Вентиляція: вмикається при вологості ≥ 65 %, вимикається при ≤ 55 %
                new ActuatorConfiguration("Ventilation", ventilation, "Humidity", () => humidity.Value,
                    "building/1/actuators/ventilation/state", "%", onLevel: 65, offLevel: 55, onWhenAbove: true),
                // Освітлення: вмикається при русі, вимикається, коли руху немає
                new ActuatorConfiguration("Lighting", lighting, "Motion", () => motion.Value ? 1 : 0,
                    "building/1/actuators/lighting/state", "", onLevel: 1, offLevel: 0, onWhenAbove: true,
                    onReason: "Motion detected", offReason: "No motion")
            ];
            var factory = new MqttClientFactory();
            using var client = factory.CreateMqttClient();
            var options = new MqttClientOptionsBuilder()
                .WithTcpServer("127.0.0.1", 1883)
                .Build();
            await client.ConnectAsync(options);

            var random = new Random(12);
            for (int i = 0; ; i++)
            {
                // Імітація коливань показів: температура 15…27 °C, вологість 40…80 %
                temperature.Value = Math.Round(21 + 6 * Math.Sin(i / 6.0) + random.NextDouble() - 0.5, 1);
                humidity.Value = Math.Round(60 + 20 * Math.Sin(i / 9.0 + 1) + 2 * (random.NextDouble() - 0.5), 0);
                motion.Value = (i / 4) % 3 != 2;

                var measuredAtUtc = DateTimeOffset.UtcNow;
                await Publish(client, "temperature", temperature.ReadValue(), "°C", measuredAtUtc);
                await Publish(client, "humidity", humidity.ReadValue(), "%", measuredAtUtc);
                await Publish(client, "motion", motion.ReadValue(), "bool", measuredAtUtc);

                Console.WriteLine(string.Format(CultureInfo.GetCultureInfo("uk-UA"),
                    "Ітерація {0}. Температура {1:0.0} °C, вологість {2:0} %, рух {3}.",
                    i + 1, temperature.Value, humidity.Value, motion.Value ? "є" : "відсутній"));

                foreach (ActuatorConfiguration actuator in actuators)
                {
                    await UpdateActuatorAsync(client, actuator);
                }
                Console.WriteLine();
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static async Task UpdateActuatorAsync(IMqttClient client, ActuatorConfiguration configuration)
        {
            string reason = configuration.Evaluate();
            bool isOn = configuration.Actuator.IsOn;

            // Публікуємо лише зміну стану (і перший стан після запуску)
            if (reason == null && configuration.PublishedState == isOn)
            {
                return;
            }

            // Час перемикання з точністю до секунди
            DateTime now = DateTime.UtcNow;
            var changedAtUtc = new DateTimeOffset(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, TimeSpan.Zero);

            string payload = JsonSerializer.Serialize(new
            {
                isOn,
                reason = reason ?? "initial state",
                changedAtUtc = changedAtUtc
            }, JsonOptions);

            // Retain: брокер зберігає останній стан, і веб бачить його одразу після підключення
            var message = new MqttApplicationMessageBuilder()
                .WithTopic(configuration.Topic)
                .WithPayload(payload)
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .WithRetainFlag()
                .Build();
            await client.PublishAsync(message);
            configuration.PublishedState = isOn;

            Console.WriteLine("Published {0} -> {1}", configuration.Topic, payload);
        }

        private static async Task Publish<T>(IMqttClient client, string sensor, T value,
            string unit, DateTimeOffset measuredAtUtc)
        {
            var payload = JsonSerializer.Serialize(new { value, unit, measuredAtUtc });
            var message = new MqttApplicationMessageBuilder()
                .WithTopic("building/1/sensors/" + sensor)
                .WithPayload(payload)
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .Build();
            await client.PublishAsync(message);
        }
    }
}

