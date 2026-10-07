using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using Microsoft.Extensions.Configuration;
namespace LeaveService.Infrastructure.Messaging;
public sealed class RabbitMqPublisher : IDisposable
{
    private readonly IConnection? _connection; private readonly IModel? _channel;
    public RabbitMqPublisher(IConfiguration configuration)
    {
        try
        {
            var factory = new ConnectionFactory { HostName = configuration["RabbitMQ:Host"] ?? "rabbitmq", Port = int.TryParse(configuration["RabbitMQ:Port"], out var p) ? p : 5672, UserName = configuration["RabbitMQ:Username"] ?? "guest", Password = configuration["RabbitMQ:Password"] ?? "guest", VirtualHost = configuration["RabbitMQ:VirtualHost"] ?? "/" };
            _connection = factory.CreateConnection(); _channel = _connection.CreateModel(); _channel.ExchangeDeclare("school.events", ExchangeType.Topic, durable: true);
        }
        catch { _connection = null; _channel = null; }
    }
    public Task PublishAsync(string eventName, object payload, CancellationToken ct = default)
    {
        if (_channel is null || !_channel.IsOpen) return Task.CompletedTask;
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { eventName, payload, occurredAtUtc = DateTime.UtcNow }));
        var props = _channel.CreateBasicProperties(); props.ContentType = "application/json"; props.DeliveryMode = 2;
        _channel.BasicPublish("school.events", $"leave.{eventName}", props, body); return Task.CompletedTask;
    }
    public void Dispose() { try { _channel?.Close(); _connection?.Close(); } catch { } }
}
