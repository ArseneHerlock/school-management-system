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
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly IConnection? _connection;
    private readonly IChannel? _channel;

    public RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger)
    {
        _logger = logger;
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = configuration["RabbitMQ:Host"] ?? "localhost",
                Port = int.TryParse(configuration["RabbitMQ:Port"], out var port) ? port : 5672,
                UserName = configuration["RabbitMQ:Username"] ?? "guest",
                Password = configuration["RabbitMQ:Password"] ?? "guest",
                VirtualHost = configuration["RabbitMQ:VirtualHost"] ?? "/",
                RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
            };

            _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
            _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();
            _channel.ExchangeDeclareAsync(
                exchange: ExchangeName,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false).GetAwaiter().GetResult();

            _logger.LogInformation(
                "RabbitMQ connected for {Service}",
                typeof(RabbitMqEventPublisher).Assembly.GetName().Name);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "RabbitMQ unavailable. The API remains available and events will be skipped until the next restart.");
        }
    }

    public void Publish(string eventName, object payload)
    {
        if (_channel is null || !_channel.IsOpen)
        {
            _logger.LogWarning(
                "RabbitMQ channel unavailable; event {EventName} was not published",
                eventName);
            return;
        }

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            Persistent = true
        };

        _channel.BasicPublishAsync(
            exchange: ExchangeName,
            routingKey: eventName,
            mandatory: false,
            basicProperties: properties,
            body: body).GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        try { _channel?.DisposeAsync().AsTask().GetAwaiter().GetResult(); } catch { }
        try { _connection?.DisposeAsync().AsTask().GetAwaiter().GetResult(); } catch { }
    }
}
