using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace SchoolManagementSystem.Messaging;

public interface IRabbitMqEventPublisher : IDisposable
{
    void Publish(string eventName, object payload);
}

public sealed class RabbitMqEventPublisher : IRabbitMqEventPublisher
{
    private const string ExchangeName = "school.events";
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly object _lock = new();
    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    private IModel? GetChannel()
    {
        if (_channel is not null && _channel.IsOpen)
            return _channel;

        lock (_lock)
        {
            if (_channel is not null && _channel.IsOpen)
                return _channel;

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

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
                _logger.LogInformation("RabbitMQ connected for StudentService on {Host}:{Port}", host, port);
                return _channel;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ unavailable for StudentService. Will retry on next publish.");
                return null;
            }
        }
    }

    public void Publish(string eventName, object payload)
    {
        try
        {
            var channel = GetChannel();
            if (channel is null || !channel.IsOpen)
            {
                _logger.LogWarning("RabbitMQ channel unavailable; event {EventName} was not published", eventName);
                return;
            }

            var eventId = Guid.NewGuid();
            var envelope = new
            {
                eventId,
                eventName,
                source = "StudentService",
                occurredAtUtc = DateTime.UtcNow,
                payload
            };

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope));
            lock (_lock)
            {
                var properties = channel.CreateBasicProperties();
                properties.ContentType = "application/json";
                properties.DeliveryMode = 2; // Persistent
                properties.MessageId = eventId.ToString();
                properties.Type = eventName;
                channel.BasicPublish(ExchangeName, eventName, properties, body);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish event {EventName} to RabbitMQ", eventName);
        }
    }

    public void Dispose()
    {
        try { _channel?.Close(); } catch { }
        try { _connection?.Close(); } catch { }
    }
}
