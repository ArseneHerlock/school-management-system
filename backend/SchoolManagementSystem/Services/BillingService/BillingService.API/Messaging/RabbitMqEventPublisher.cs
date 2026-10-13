using System.Text;
using System.Text.Json;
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
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly object _lock = new();
    private IConnection? _connection;
    private IModel? _channel;
    private string? _declaredExchange;

    public RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
        // Lazy connect on first publish - never block or crash startup
    }

    private bool EnsureConnected()
    {
        lock (_lock)
        {
            if (_channel is not null && _channel.IsOpen && _connection is not null && _connection.IsOpen)
            {
                return true;
            }

            try
            {
                _channel?.Dispose();
                _connection?.Dispose();
            }
            catch { }

            _channel = null;
            _connection = null;
            _declaredExchange = null;

            try
            {
                var host = _configuration["RabbitMQ:Host"]
                    ?? _configuration["RabbitMQ:HostName"]
                    ?? "localhost";
                var port = int.TryParse(_configuration["RabbitMQ:Port"], out var p) ? p : 5672;
                var username = _configuration["RabbitMQ:Username"]
                    ?? _configuration["RabbitMQ:UserName"]
                    ?? "guest";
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

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                var exchange = _configuration["RabbitMQ:Exchange"] ?? "school.events";
                _channel.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true, autoDelete: false);
                _declaredExchange = exchange;

                _logger.LogInformation("RabbitMQ connected for BillingService on {Host}:{Port}", host, port);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to connect to RabbitMQ for BillingService. Event publishing will be skipped.");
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

            lock (_lock)
            {
                if (_channel is null || !_channel.IsOpen)
                {
                    _logger.LogWarning("RabbitMQ channel not open; event {RoutingKey} was not published", routingKey);
                    return false;
                }

                var eventId = Guid.NewGuid().ToString();
                var exchange = _configuration["RabbitMQ:Exchange"] ?? "school.events";
                if (_declaredExchange != exchange)
                {
                    _channel.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true, autoDelete: false);
                    _declaredExchange = exchange;
                }

                var envelope = new
                {
                    eventId = eventId,
                    eventName = routingKey,
                    source = "BillingService",
                    occurredAtUtc = DateTime.UtcNow.ToString("o"),
                    payload = payload
                };

                var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
                var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope, jsonOptions));

                var properties = _channel.CreateBasicProperties();
                properties.ContentType = "application/json";
                properties.DeliveryMode = 2; // Persistent
                properties.MessageId = eventId;
                properties.Type = routingKey;

                _channel.BasicPublish(exchange, routingKey, properties, body);
                _logger.LogInformation("Published event {RoutingKey} with id {EventId}", routingKey, eventId);
                return true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish event {RoutingKey} to RabbitMQ", routingKey);
            return false;
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            try { _channel?.Dispose(); } catch { }
            try { _connection?.Dispose(); } catch { }
            _channel = null;
            _connection = null;
        }
    }
}
