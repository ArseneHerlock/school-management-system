using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace AttendanceService.Infrastructure.Messaging;

public class AttendanceEvent
{
    public Guid HocSinhId { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public DateTime Ngay { get; set; }
    public TimeSpan? GioDen { get; set; }
    public TimeSpan? GioVe { get; set; }
}

public interface IRabbitMQPublisher
{
    void PublishAttendanceEvent(AttendanceEvent attendanceEvent);
    Task<bool> PublishAsync(string routingKey, object payload, CancellationToken ct = default);
}

public sealed class RabbitMQPublisher : IRabbitMQPublisher, IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMQPublisher> _logger;
    private readonly object _syncRoot = new();
    private IConnection? _connection;
    private IModel? _channel;
    private bool _disposed;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public RabbitMQPublisher(IConfiguration configuration, ILogger<RabbitMQPublisher> logger)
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

                _logger.LogInformation("AttendanceService RabbitMQPublisher connected to {Host}:{Port}, exchange '{Exchange}'.", host, port, exchange);
                return _channel;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AttendanceService RabbitMQPublisher failed to connect to RabbitMQ. Events will not be published.");
                _channel = null;
                _connection = null;
                return null;
            }
        }
    }

    public void PublishAttendanceEvent(AttendanceEvent attendanceEvent)
    {
        try
        {
            PublishAsync("attendance.checked-in", attendanceEvent).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish attendance event synchronously.");
        }
    }

    public Task<bool> PublishAsync(string routingKey, object payload, CancellationToken ct = default)
    {
        if (_disposed)
        {
            _logger.LogWarning("PublishAsync called after RabbitMQPublisher was disposed.");
            return Task.FromResult(false);
        }

        try
        {
            var channel = EnsureChannel();
            if (channel is null || !channel.IsOpen)
            {
                _logger.LogWarning("RabbitMQ channel unavailable. Skipping publish for routing key {RoutingKey}.", routingKey);
                return Task.FromResult(false);
            }

            var key = (routingKey ?? string.Empty).Trim().ToLowerInvariant();
            if (!key.StartsWith("attendance."))
            {
                key = $"attendance.{key}";
            }
            var eventName = key;
            var eventId = Guid.NewGuid().ToString();

            var envelope = new
            {
                eventId,
                eventName,
                source = "AttendanceService",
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
                props.Type = eventName;

                channel.BasicPublish(exchange, key, props, body);
            }

            _logger.LogInformation("Published attendance event {EventName} with routing key '{RoutingKey}'.", eventName, key);
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish event {RoutingKey} to RabbitMQ. Never throw to caller.", routingKey);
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
