using System.Text.Json;
using MQTTnet;
using SmartFoodBox.Api.DTOs;
using SmartFoodBox.Api.Services;

namespace SmartFoodBox.Api.Workers;

public class MqttTelemetryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<MqttTelemetryWorker> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public MqttTelemetryWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<MqttTelemetryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var brokerHost = _config["MqttSettings:BrokerHost"] ?? "localhost";
        var brokerPort = _config.GetValue<int>("MqttSettings:BrokerPort", 1883);
        var topic = _config["MqttSettings:Topic"] ?? "smartbox/+/telemetry";
        var username = _config["MqttSettings:Username"];
        var password = _config["MqttSettings:Password"];
        var useTls = _config.GetValue<bool>("MqttSettings:UseTls", false);

        var factory = new MqttClientFactory();
        using var mqttClient = factory.CreateMqttClient();

        var optionsBuilder = new MqttClientOptionsBuilder()
            .WithTcpServer(brokerHost, brokerPort)
            .WithClientId($"smartfoodbox-api-{Guid.NewGuid():N}")
            .WithCleanSession();

        if (!string.IsNullOrWhiteSpace(username))
        {
            optionsBuilder.WithCredentials(username, password);
        }

        if (useTls)
        {
            optionsBuilder.WithTlsOptions(o => o.UseTls());
        }

        var clientOptions = optionsBuilder.Build();

        mqttClient.ApplicationMessageReceivedAsync += async e =>
        {
            try
            {
                //smartbox/{deviceCode}/telemetry
                var segments = e.ApplicationMessage.Topic.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (segments.Length < 3) return;

                var deviceCode = segments[1];
                var rawPayload = e.ApplicationMessage.ConvertPayloadToString();
                var dto = JsonSerializer.Deserialize<TelemetryPayloadDto>(rawPayload, JsonOptions);

                if (dto is null) return;

                using var scope = _scopeFactory.CreateScope();
                var telemetryService = scope.ServiceProvider.GetRequiredService<TelemetryService>();
                await telemetryService.ProcessTelemetryAsync(deviceCode, dto, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process incoming MQTT message on topic '{Topic}'.", e.ApplicationMessage.Topic);
            }
        };

        var subscribed = false;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!mqttClient.IsConnected)
                {
                    subscribed = false;
                    await mqttClient.ConnectAsync(clientOptions, stoppingToken);
                }

                // Tracked separately from the connection: the broker can accept the client but refuse the topic
                if (!subscribed)
                {
                    var subscribeOptions = factory.CreateSubscribeOptionsBuilder()
                        .WithTopicFilter(topic)
                        .Build();

                    var result = await mqttClient.SubscribeAsync(subscribeOptions, stoppingToken);
                    var refused = result.Items.FirstOrDefault(i => i.ResultCode > MqttClientSubscribeResultCode.GrantedQoS2);
                    if (refused is not null)
                        throw new InvalidOperationException($"subscription to '{topic}' was refused: {refused.ResultCode}");

                    subscribed = true;
                    _logger.LogInformation("Connected to MQTT broker at {Host}:{Port} (TLS: {UseTls}) and subscribed to '{Topic}'.", brokerHost, brokerPort, useTls, topic);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning("MQTT broker connection failed ({Message}). Retrying in 5 seconds...", ex.Message);
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}