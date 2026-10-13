using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace AssessmentService.Infrastructure.Messaging;

public sealed class RabbitMqPublisher : IDisposable
{
    private readonly IConfiguration _cfg;
    private readonly ILogger<RabbitMqPublisher> _logger;
    private readonly object _lock = new();
    private IConnection? _connection;
    private IModel? _channel;
    private bool _disposed;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public RabbitMqPublisher(IConfiguration cfg, ILogger<RabbitMqPublisher> logger)
    {
        _cfg = cfg;
        _logger = logger;
    }

    private IModel? GetChannel()
    {
        if (_disposed) return null;
        if (_channel is not null && _channel.IsOpen) return _channel;

        lock (_lock)
        {
            if (_disposed) return null;
            if (_channel is not null && _channel.IsOpen) return _channel;

            try
            {
                var host = _cfg["RabbitMQ:Host"] ?? _cfg["RabbitMQ:HostName"] ?? "localhost";
                var port = int.TryParse(_cfg["RabbitMQ:Port"], out var p) ? p : 5672;
                var username = _cfg["RabbitMQ:Username"] ?? _cfg["RabbitMQ:UserName"] ?? "guest";
                var password = _cfg["RabbitMQ:Password"] ?? "guest";
                var virtualHost = _cfg["RabbitMQ:VirtualHost"] ?? "/";

                var factory = new ConnectionFactory
                {
                    HostName = host,
                    Port = port,
                    UserName = username,
                    Password = password,
                    VirtualHost = virtualHost,
                    AutomaticRecoveryEnabled = true,
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
                };

                try { _channel?.Close(); _channel?.Dispose(); } catch { }
                try { _connection?.Close(); _connection?.Dispose(); } catch { }

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();

                var exchange = _cfg["RabbitMQ:Exchange"] ?? "school.events";
                _channel.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true, autoDelete: false);

                return _channel;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to connect to RabbitMQ broker for AssessmentService. Will retry on next publish.");
                _channel = null;
                _connection = null;
                return null;
            }
        }
    }

    public Task<bool> PublishAsync(string routingKey, object payload, CancellationToken ct = default)
    {
        try
        {
            var normalizedKey = routingKey.StartsWith("assessment.", StringComparison.OrdinalIgnoreCase)
                ? routingKey.ToLowerInvariant()
                : $"assessment.{routingKey.ToLowerInvariant()}";

            var channel = GetChannel();
            if (channel is null || !channel.IsOpen)
            {
                _logger.LogWarning("RabbitMQ channel unavailable; event '{RoutingKey}' was not published.", normalizedKey);
                return Task.FromResult(false);
            }

            var eventId = Guid.NewGuid();
            var envelope = new
            {
                eventId,
                eventName = normalizedKey,
                source = "AssessmentService",
                occurredAtUtc = DateTime.UtcNow,
                payload
            };

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope, JsonOptions));

            lock (_lock)
            {
                if (channel.IsOpen)
                {
                    var props = channel.CreateBasicProperties();
                    props.ContentType = "application/json";
                    props.DeliveryMode = 2; // Persistent
                    props.MessageId = eventId.ToString();
                    props.Type = normalizedKey;

                    var exchange = _cfg["RabbitMQ:Exchange"] ?? "school.events";
                    channel.BasicPublish(exchange, normalizedKey, props, body);
                    return Task.FromResult(true);
                }
                else
                {
                    _logger.LogWarning("RabbitMQ channel closed before publish of '{RoutingKey}'.", normalizedKey);
                    return Task.FromResult(false);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error publishing RabbitMQ event '{RoutingKey}'.", routingKey);
            return Task.FromResult(false);
        }
    }

    public void Publish(string key, object data)
    {
        _ = PublishAsync(key, data);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        lock (_lock)
        {
            try { _channel?.Close(); _channel?.Dispose(); } catch { }
            try { _connection?.Close(); _connection?.Dispose(); } catch { }
            _channel = null;
            _connection = null;
        }
    }
}