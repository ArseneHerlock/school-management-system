using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace SchoolManagementSystem.Messaging;

public interface IRabbitMqEventPublisher : IDisposable
{
    void Publish(string eventName, object payload);
    Task<bool> PublishAsync(string routingKey, object payload, CancellationToken ct = default);
}

public sealed class RabbitMqEventPublisher : IRabbitMqEventPublisher
{
    private const string ExchangeName = "school.events";
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly object _publishLock = new();
    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    private bool EnsureConnected()
    {
        if (_channel is not null && _channel.IsOpen && _connection is not null && _connection.IsOpen)
        {
            return true;
        }

        lock (_publishLock)
        {
            if (_channel is not null && _channel.IsOpen && _connection is not null && _connection.IsOpen)
            {
                return true;
            }

            try
            {
                var host = _configuration["RabbitMQ:Host"] ?? _configuration["RabbitMQ:HostName"] ?? "localhost";
                var factory = new ConnectionFactory
                {
                    HostName = host,
                    Port = int.TryParse(_configuration["RabbitMQ:Port"], out var port) ? port : 5672,
                    UserName = _configuration["RabbitMQ:Username"] ?? "guest",
                    Password = _configuration["RabbitMQ:Password"] ?? "guest",
                    VirtualHost = _configuration["RabbitMQ:VirtualHost"] ?? "/",
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5),
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
                };

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
                _logger.LogInformation("RabbitMQ connected to topic exchange '{Exchange}' for MediaService", ExchangeName);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ unavailable for MediaService.");
                return false;
            }
        }
    }

    private bool PublishInternal(string routingKey, object payload)
    {
        try
        {
            if (!EnsureConnected())
            {
                _logger.LogWarning("RabbitMQ channel unavailable; skipping media event {RoutingKey}", routingKey);
                return false;
            }

            var eventId = Guid.NewGuid();
            var envelope = new
            {
                eventId = eventId.ToString(),
                eventName = routingKey,
                source = "MediaService",
                occurredAtUtc = DateTime.UtcNow.ToString("o"),
                payload
            };

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));

            lock (_publishLock)
            {
                if (_channel is null || !_channel.IsOpen)
                {
                    _logger.LogWarning("RabbitMQ channel not open; skipping media event {RoutingKey}", routingKey);
                    return false;
                }

                var properties = _channel.CreateBasicProperties();
                properties.ContentType = "application/json";
                properties.DeliveryMode = 2; // Persistent
                properties.MessageId = eventId.ToString();
                properties.Type = routingKey;

                _channel.BasicPublish(ExchangeName, routingKey, properties, body);
            }

            _logger.LogInformation("Published media event {RoutingKey} with id {EventId}", routingKey, eventId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish media event {RoutingKey}", routingKey);
            return false;
        }
    }

    public void Publish(string eventName, object payload)
    {
        PublishInternal(eventName, payload);
    }

    public Task<bool> PublishAsync(string routingKey, object payload, CancellationToken ct = default)
    {
        return Task.FromResult(PublishInternal(routingKey, payload));
    }

    public void Dispose()
    {
        try { _channel?.Close(); } catch { }
        try { _connection?.Close(); } catch { }
        try { _channel?.Dispose(); } catch { }
        try { _connection?.Dispose(); } catch { }
    }
}
