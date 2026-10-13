using System;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace SchoolManagementSystem.Messaging;

public interface IRabbitMqEventPublisher : IDisposable
{
    void Publish(string eventName, object payload);
    Task<bool> PublishAsync(string routingKey, object payload, CancellationToken ct = default);
}

public sealed class RabbitMqEventPublisher : IRabbitMqEventPublisher
{
    private const string DefaultExchange = "school.events";
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly object _lock = new();

    private IConnection? _connection;
    private IModel? _channel;
    private bool _exchangeDeclared;

    public RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    private string ExchangeName =>
        _configuration["RabbitMQ:Exchange"] ?? DefaultExchange;

    private void EnsureConnected()
    {
        lock (_lock)
        {
            if (_connection != null && _connection.IsOpen && _channel != null && _channel.IsOpen)
            {
                return;
            }

            try
            {
                _channel?.Dispose();
                _connection?.Dispose();
            }
            catch
            {
                // ignore disposal errors on stale instances
            }

            _channel = null;
            _connection = null;
            _exchangeDeclared = false;

            try
            {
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
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
                };

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
                _exchangeDeclared = true;

                _logger.LogInformation("RabbitMQ connected to {Host}:{Port} with exchange '{Exchange}' for StaffService", host, port, ExchangeName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to connect to RabbitMQ for StaffService. Event publishing will be skipped.");
                _channel = null;
                _connection = null;
                _exchangeDeclared = false;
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
            EnsureConnected();

            lock (_lock)
            {
                if (_channel == null || !_channel.IsOpen)
                {
                    _logger.LogWarning("RabbitMQ channel unavailable; event '{RoutingKey}' was not published", routingKey);
                    return false;
                }

                if (!_exchangeDeclared)
                {
                    _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
                    _exchangeDeclared = true;
                }

                var eventId = Guid.NewGuid().ToString("D");
                var envelope = new
                {
                    eventId = eventId,
                    eventName = routingKey,
                    source = "StaffService",
                    occurredAtUtc = DateTime.UtcNow.ToString("O"),
                    payload = payload
                };

                var json = JsonSerializer.Serialize(envelope, new JsonSerializerOptions(JsonSerializerDefaults.Web));
                var body = Encoding.UTF8.GetBytes(json);

                var properties = _channel.CreateBasicProperties();
                properties.ContentType = "application/json";
                properties.DeliveryMode = 2; // Persistent
                properties.MessageId = eventId;
                properties.Type = routingKey;

                _channel.BasicPublish(ExchangeName, routingKey, properties, body);
                _logger.LogDebug("Published event '{RoutingKey}' with id {EventId}", routingKey, eventId);
                return true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error publishing event '{RoutingKey}' to RabbitMQ", routingKey);
            return false;
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            try { _channel?.Close(); } catch { }
            try { _channel?.Dispose(); } catch { }
            try { _connection?.Close(); } catch { }
            try { _connection?.Dispose(); } catch { }
            _channel = null;
            _connection = null;
        }
    }
}
