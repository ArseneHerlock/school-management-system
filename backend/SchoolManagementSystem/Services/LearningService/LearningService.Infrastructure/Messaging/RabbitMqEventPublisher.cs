using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace LearningService.Infrastructure.Messaging;

public sealed class RabbitMqEventPublisher : IRabbitMqEventPublisher, IDisposable
{
    private const string ExchangeName = "school.events";
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly object _lock = new();
    private IConnection? _connection;
    private IModel? _channel;
    private bool _disposed;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger)
    {
        _configuration = configuration;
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
                var host = _configuration["RabbitMQ:Host"] ?? _configuration["RabbitMQ:HostName"] ?? "localhost";
                var port = int.TryParse(_configuration["RabbitMQ:Port"], out var p) ? p : 5672;
                var username = _configuration["RabbitMQ:Username"] ?? _configuration["RabbitMQ:UserName"] ?? "guest";
                var password = _configuration["RabbitMQ:Password"] ?? "guest";
                var virtualHost = _configuration["RabbitMQ:VirtualHost"] ?? "/";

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

                var exchange = _configuration["RabbitMQ:Exchange"] ?? ExchangeName;
                _channel.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true, autoDelete: false);

                return _channel;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "LearningService could not connect to RabbitMQ broker. Will retry on next publish.");
                _channel = null;
                _connection = null;
                return null;
            }
        }
    }

    public Task<bool> PublishAsync(string eventName, object payload, CancellationToken ct = default)
    {
        try
        {
            var channel = GetChannel();
            if (channel is null || !channel.IsOpen)
            {
                _logger.LogWarning("RabbitMQ channel unavailable; event {EventName} was not published.", eventName);
                return Task.FromResult(false);
            }

            var eventId = Guid.NewGuid();
            var envelope = new
            {
                eventId,
                eventName,
                source = "LearningService",
                occurredAtUtc = DateTime.UtcNow,
                payload
            };

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope, JsonOptions));

            lock (_lock)
            {
                if (channel.IsOpen)
                {
                    var properties = channel.CreateBasicProperties();
                    properties.ContentType = "application/json";
                    properties.DeliveryMode = 2; // Persistent
                    properties.MessageId = eventId.ToString();
                    properties.Type = eventName;

                    var exchange = _configuration["RabbitMQ:Exchange"] ?? ExchangeName;
                    channel.BasicPublish(exchange, eventName, properties, body);
                    return Task.FromResult(true);
                }
                else
                {
                    _logger.LogWarning("RabbitMQ channel closed before publishing event {EventName}.", eventName);
                    return Task.FromResult(false);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error publishing RabbitMQ event {EventName}.", eventName);
            return Task.FromResult(false);
        }
    }

    public bool Publish(string eventName, object payload)
    {
        try
        {
            return PublishAsync(eventName, payload).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error publishing RabbitMQ event synchronously {EventName}.", eventName);
            return false;
        }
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
