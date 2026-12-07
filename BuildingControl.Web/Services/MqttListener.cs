using System.Text.Json;
using BuildingControl.Web.Models;
using BuildingControl.Web.Notifications;
using Microsoft.Extensions.Options;
using MQTTnet;

namespace BuildingControl.Web.Services
{
    public sealed class MqttListener : BackgroundService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        private readonly LiveValuesCache _cache;
        private readonly ActuatorStateCache _actuatorCache;
        private readonly AlarmMonitor _alarms;
        private readonly MqttSettings _settings;
        private readonly ILogger<MqttListener> _logger;

        public MqttListener(LiveValuesCache cache, ActuatorStateCache actuatorCache, AlarmMonitor alarms, IOptions<MqttSettings> settings, ILogger<MqttListener> logger)
        {
            _cache = cache;
            _actuatorCache = actuatorCache;
            _alarms = alarms;
            _settings = settings.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var factory = new MqttClientFactory();
            using IMqttClient client = factory.CreateMqttClient();
            client.ApplicationMessageReceivedAsync += OnMessageReceivedAsync;

            MqttClientOptions options = new MqttClientOptionsBuilder()
                .WithTcpServer(_settings.Host, _settings.Port)
                .Build();

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (!client.IsConnected)
                    {
                        await client.ConnectAsync(options, stoppingToken);
                        await client.SubscribeAsync(factory.CreateSubscribeOptionsBuilder()
                            .WithTopicFilter(_settings.TopicFilter)
                            .WithTopicFilter(_settings.ActuatorTopicFilter)
                            .Build(), stoppingToken);
                        _logger.LogInformation("Підключено до MQTT {Host}:{Port}, підписка на {Filter}",
                            _settings.Host, _settings.Port, _settings.TopicFilter);
                    }
                    await Task.Delay(5000, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("MQTT-брокер недоступний: {Message}. Повтор через 5 с", ex.Message);
                    await Task.Delay(5000, stoppingToken);
                }
            }
        }

        private async Task OnMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs e)
        {
            string topic = e.ApplicationMessage.Topic;
            string json = e.ApplicationMessage.ConvertPayloadToString();
            try
            {
                // Стан виконавчих механізмів приходить в окремих топіках
                if (topic.Contains("/actuators/"))
                {
                    ActuatorPayload? a = JsonSerializer.Deserialize<ActuatorPayload>(json, JsonOptions);
                    if (a is not null)
                    {
                        _actuatorCache.Update(new ActuatorState
                        {
                            Topic = topic,
                            IsOn = a.IsOn,
                            Reason = a.Reason,
                            ChangedAtUtc = a.ChangedAtUtc
                        });
                    }
                    return;
                }

                MqttPayload? p = JsonSerializer.Deserialize<MqttPayload>(json, JsonOptions);
                if (p is not null)
                {
                    var reading = new SensorReading
                    {
                        Topic = e.ApplicationMessage.Topic,
                        Value = p.Value.Clone(),
                        Unit = p.Unit,
                        MeasuredAtUtc = p.MeasuredAtUtc
                    };
                    _cache.Update(reading);
                    // Серверна перевірка порога; збій сповіщення не зупиняє підписку
                    await _alarms.CheckAsync(reading);
                }
            }
            catch (JsonException ex)
            {
                _logger.LogWarning("Некоректне повідомлення у {Topic}: {Message}", e.ApplicationMessage.Topic, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не вдалося обробити повідомлення");
            }
        }

        private sealed class ActuatorPayload
        {
            public bool IsOn { get; set; }
            public string Reason { get; set; } = string.Empty;
            public DateTimeOffset ChangedAtUtc { get; set; }
        }
    }
}
