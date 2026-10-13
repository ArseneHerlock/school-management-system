using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace LeaveService.Infrastructure.Messaging;

public sealed class RabbitMqPublisher : IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqPublisher> _logger;
    private readonly object _syncRoot = new();
    private IConnection? _connection;
    private IModel? _channel;
    private bool _disposed;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public RabbitMqPublisher(IConfiguration configuration, ILogger<RabbitMqPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    private IModel? EnsureChannel()
    {
        if (_disposed) return null;

        lock (_syncRoot)
        {
            if (_channel is not null && _channel.IsOpen)
            {
                return _channel;
            }

            try
            {
                try { _channel?.Dispose(); } catch { }
                try { _connection?.Dispose(); } catch { }

                var host = _configuration["RabbitMQ:Host"]
                    ?? _configuration["RabbitMQ:HostName"]
                    ?? "localhost";
                var portStr = _configuration["RabbitMQ:Port"];
                var port = int.TryParse(portStr, out var p) ? p : 5672;
                var username = _configuration["RabbitMQ:Username"]
                    ?? _configuration["RabbitMQ:UserName"]
                    ?? "guest";
                var password = _configuration["RabbitMQ:Password"] ?? "guest";
                var virtualHost = _configuration["RabbitMQ:VirtualHost"] ?? "/";
                var exchange = _configuration["RabbitMQ:Exchange"] ?? "school.events";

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

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true);

                _logger.LogInformation("LeaveService RabbitMqPublisher successfully connected to {Host}:{Port}, exchange '{Exchange}'.", host, port, exchange);
                return _channel;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "LeaveService RabbitMqPublisher failed to connect to RabbitMQ. Events will not be published.");
                _channel = null;
                _connection = null;
                return null;
            }
        }
    }

    public Task<bool> PublishAsync(string eventName, object payload, CancellationToken ct = default)
    {
        if (_disposed)
        {
            _logger.LogWarning("PublishAsync called after RabbitMqPublisher was disposed.");
            return Task.FromResult(false);
        }

        try
        {
            var channel = EnsureChannel();
            if (channel is null || !channel.IsOpen)
            {
                _logger.LogWarning("RabbitMQ channel unavailable. Skipping publish for event {EventName}.", eventName);
                return Task.FromResult(false);
            }

            var action = (eventName ?? string.Empty).Trim().ToLowerInvariant();
            var routingKey = action.StartsWith("leave.") ? action : $"leave.{action}";
            var canonicalEventName = routingKey;
            var eventId = Guid.NewGuid().ToString();

            var envelope = new
            {
                eventId,
                eventName = canonicalEventName,
                source = "LeaveService",
                occurredAtUtc = DateTime.UtcNow,
                payload
            };

            var json = JsonSerializer.Serialize(envelope, JsonOptions);
            var body = Encoding.UTF8.GetBytes(json);

            var exchange = _configuration["RabbitMQ:Exchange"] ?? "school.events";

            lock (_syncRoot)
            {
                var props = channel.CreateBasicProperties();
                props.ContentType = "application/json";
                props.DeliveryMode = 2; // Persistent
                props.MessageId = eventId;
                props.Type = canonicalEventName;

                channel.BasicPublish(exchange, routingKey, props, body);
            }

            _logger.LogInformation("Published event {EventName} to exchange '{Exchange}' with routing key '{RoutingKey}'.", canonicalEventName, exchange, routingKey);
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish event {EventName} to RabbitMQ. Swallow exception per convention.", eventName);
            return Task.FromResult(false);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        lock (_syncRoot)
        {
            _disposed = true;
            try { _channel?.Close(); _channel?.Dispose(); } catch { }
            try { _connection?.Close(); _connection?.Dispose(); } catch { }
            _channel = null;
            _connection = null;
        }
    }
}
