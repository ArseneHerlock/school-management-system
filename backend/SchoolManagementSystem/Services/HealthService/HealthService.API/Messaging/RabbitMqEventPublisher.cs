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
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly object _syncLock = new();
    private readonly string _serviceName = "HealthService";
    private readonly string _exchangeName;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private IConnection? _connection;
    private IModel? _channel;
    private bool _disposed;

    public RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
        _exchangeName = configuration["RabbitMQ:Exchange"] ?? "school.events";
    }

    private bool EnsureConnected()
    {
        if (_disposed) return false;

        if (_channel != null && _channel.IsOpen && _connection != null && _connection.IsOpen)
        {
            return true;
        }

        lock (_syncLock)
        {
            if (_channel != null && _channel.IsOpen && _connection != null && _connection.IsOpen)
            {
                return true;
            }

            try
            {
                try { _channel?.Dispose(); } catch { }
                try { _connection?.Dispose(); } catch { }
                _channel = null;
                _connection = null;

                var host = _configuration["RabbitMQ:Host"]
                    ?? _configuration["RabbitMQ:HostName"]
                    ?? "localhost";
                var portStr = _configuration["RabbitMQ:Port"];
                var port = int.TryParse(portStr, out var p) ? p : 5672;
                var user = _configuration["RabbitMQ:Username"]
                    ?? _configuration["RabbitMQ:UserName"]
                    ?? "guest";
                var pass = _configuration["RabbitMQ:Password"] ?? "guest";
                var vhost = _configuration["RabbitMQ:VirtualHost"] ?? "/";

                var factory = new ConnectionFactory
                {
                    HostName = host,
                    Port = port,
                    UserName = user,
                    Password = pass,
                    VirtualHost = vhost,
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5),
                    AutomaticRecoveryEnabled = true
                };

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.ExchangeDeclare(_exchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
                _logger.LogInformation("RabbitMQ connected for {Service} on {Host}:{Port} with exchange {Exchange}", _serviceName, host, port, _exchangeName);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ connection failed for {Service}. Event publishing will be skipped.", _serviceName);
                return false;
            }
        }
    }

    public Task<bool> PublishAsync(string routingKey, object payload, CancellationToken ct = default)
    {
        return Task.FromResult(PublishInternal(routingKey, payload));
    }

    public void Publish(string eventName, object payload)
    {
        PublishInternal(eventName, payload);
    }

    private bool PublishInternal(string routingKey, object payload)
    {
        try
        {
            if (!EnsureConnected())
            {
                _logger.LogWarning("RabbitMQ unavailable; event {RoutingKey} was not published", routingKey);
                return false;
            }

            var eventId = Guid.NewGuid().ToString();
            var envelope = new
            {
                eventId = eventId,
                eventName = routingKey,
                source = _serviceName,
                occurredAtUtc = DateTime.UtcNow.ToString("o"),
                payload
            };

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope, _jsonOptions));

            lock (_syncLock)
            {
                if (_channel == null || !_channel.IsOpen)
                {
                    _logger.LogWarning("RabbitMQ channel not open; event {RoutingKey} not published", routingKey);
                    return false;
                }

                var properties = _channel.CreateBasicProperties();
                properties.ContentType = "application/json";
                properties.DeliveryMode = 2; // Persistent
                properties.MessageId = eventId;
                properties.Type = routingKey;

                _channel.BasicPublish(
                    exchange: _exchangeName,
                    routingKey: routingKey,
                    basicProperties: properties,
                    body: body);
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish RabbitMQ event {RoutingKey} for {Service}", routingKey, _serviceName);
            return false;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        lock (_syncLock)
        {
            try { _channel?.Dispose(); } catch { }
            try { _connection?.Dispose(); } catch { }
            _channel = null;
            _connection = null;
        }
    }
}
