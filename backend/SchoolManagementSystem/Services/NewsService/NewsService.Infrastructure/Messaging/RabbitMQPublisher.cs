using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NewsService.Application.Interfaces;
using RabbitMQ.Client;

namespace NewsService.Infrastructure.Messaging;

public sealed class RabbitMQPublisher : INewsEventPublisher, IDisposable
{
    private const string ExchangeName = "news.events";
    private readonly ILogger<RabbitMQPublisher> _logger;
    private readonly IConnection? _connection;
    private readonly IModel? _channel;
    private readonly object _publishLock = new();

    public RabbitMQPublisher(IConfiguration config, ILogger<RabbitMQPublisher> logger)
    {
        _logger = logger;

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = config["RabbitMQ:Host"] ?? "localhost",
                Port = int.TryParse(config["RabbitMQ:Port"], out var port) ? port : 5672,
                UserName = config["RabbitMQ:Username"] ?? "guest",
                Password = config["RabbitMQ:Password"] ?? "guest",
                VirtualHost = config["RabbitMQ:VirtualHost"] ?? "/",
                RequestedConnectionTimeout = TimeSpan.FromSeconds(5),
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            _channel.ExchangeDeclare(ExchangeName, ExchangeType.Fanout, durable: true, autoDelete: false);
            _logger.LogInformation("RabbitMQ connected successfully for NewsService.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "RabbitMQ unavailable. News events will be skipped until the service restarts.");
        }
    }

    public void Publish(NewsEvent newsEvent)
    {
        if (_channel is null || !_channel.IsOpen)
        {
            _logger.LogWarning(
                "RabbitMQ channel unavailable; skipping news event {Action} for {NewsId}.",
                newsEvent.Action,
                newsEvent.NewsId);
            return;
        }

        try
        {
            lock (_publishLock)
            {
                var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(newsEvent));
                var properties = _channel.CreateBasicProperties();
                properties.ContentType = "application/json";
                properties.DeliveryMode = 2;

                _channel.BasicPublish(ExchangeName, string.Empty, properties, body);
            }
            _logger.LogInformation(
                "Published news event {Action} for {NewsId}.",
                newsEvent.Action,
                newsEvent.NewsId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to publish news event {Action} for {NewsId}.",
                newsEvent.Action,
                newsEvent.NewsId);
        }
    }

    public void Dispose()
    {
        try { _channel?.Close(); } catch { }
        try { _connection?.Close(); } catch { }
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
