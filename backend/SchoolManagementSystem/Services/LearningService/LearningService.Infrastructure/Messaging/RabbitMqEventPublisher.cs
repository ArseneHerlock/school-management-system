using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace LearningService.Infrastructure.Messaging;

public sealed class RabbitMqEventPublisher : IRabbitMqEventPublisher, IDisposable
{
    private const string ExchangeName = "school.events";
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly IConnection? _connection;
    private readonly IModel? _channel;
    public RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger)
    {
        _logger = logger;
        try
        {
            var factory = new ConnectionFactory { HostName = configuration["RabbitMQ:Host"] ?? "localhost", Port = int.TryParse(configuration["RabbitMQ:Port"], out var p) ? p : 5672, UserName = configuration["RabbitMQ:Username"] ?? "guest", Password = configuration["RabbitMQ:Password"] ?? "guest", VirtualHost = configuration["RabbitMQ:VirtualHost"] ?? "/", RequestedConnectionTimeout = TimeSpan.FromSeconds(5) };
            _connection = factory.CreateConnection(); _channel = _connection.CreateModel();
            _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
        }
        catch (Exception ex) { _logger.LogError(ex, "LearningService could not connect to RabbitMQ."); }
    }
    public bool Publish(string eventName, object payload)
    {
        if (_channel is null || !_channel.IsOpen) { _logger.LogError("RabbitMQ unavailable; event {EventName} was not published.", eventName); return false; }
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { eventId = Guid.NewGuid(), eventName, occurredAtUtc = DateTime.UtcNow, data = payload }));
        var properties = _channel.CreateBasicProperties(); properties.ContentType = "application/json"; properties.DeliveryMode = 2; properties.MessageId = Guid.NewGuid().ToString();
        _channel.BasicPublish(ExchangeName, eventName, properties, body); return true;
    }
    public void Dispose() { try { _channel?.Close(); } catch { } try { _connection?.Close(); } catch { } }
}
