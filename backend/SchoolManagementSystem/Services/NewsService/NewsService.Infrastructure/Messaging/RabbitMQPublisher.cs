using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NewsService.Application.Interfaces;
using RabbitMQ.Client;

namespace NewsService.Infrastructure.Messaging;

public sealed class RabbitMQPublisher : INewsEventPublisher, IDisposable
{
    private const string ExchangeName = "school.events";
    private readonly IConfiguration _config;
    private readonly ILogger<RabbitMQPublisher> _logger;
    private readonly object _publishLock = new();
    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMQPublisher(IConfiguration config, ILogger<RabbitMQPublisher> logger)
    {
        _config = config;
        _logger = logger;
    }

    private bool EnsureConnected()
    {
        if (_channel is not null && _channel.IsOpen && _connection is not null && _connection.IsOpen)
        {
            return true;
        }

        lock (_publishLock)
        {
            if (_channel is not null && _channel.IsOpen && _connection is not null && _connection.IsOpen)
            {
                return true;
            }

            try
            {
                var host = _config["RabbitMQ:Host"] ?? _config["RabbitMQ:HostName"] ?? "localhost";
                var factory = new ConnectionFactory
                {
                    HostName = host,
                    Port = int.TryParse(_config["RabbitMQ:Port"], out var port) ? port : 5672,
                    UserName = _config["RabbitMQ:Username"] ?? "guest",
                    Password = _config["RabbitMQ:Password"] ?? "guest",
                    VirtualHost = _config["RabbitMQ:VirtualHost"] ?? "/",
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5),
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
                };

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
                _logger.LogInformation("RabbitMQ connected to topic exchange '{Exchange}' for NewsService.", ExchangeName);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ unavailable for NewsService.");
                return false;
            }
        }
    }

    private bool PublishInternal(string routingKey, object payload)
    {
        try
        {
            if (!EnsureConnected())
            {
                _logger.LogWarning("RabbitMQ unavailable; skipping news event {RoutingKey}.", routingKey);
                return false;
            }

            var eventId = Guid.NewGuid();
            var envelope = new
            {
                eventId = eventId.ToString(),
                eventName = routingKey,
                source = "NewsService",
                occurredAtUtc = DateTime.UtcNow.ToString("o"),
                payload
            };

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));

            lock (_publishLock)
            {
                if (_channel is null || !_channel.IsOpen)
                {
                    _logger.LogWarning("RabbitMQ channel not open; skipping news event {RoutingKey}.", routingKey);
                    return false;
                }

                var properties = _channel.CreateBasicProperties();
                properties.ContentType = "application/json";
                properties.DeliveryMode = 2; // Persistent
                properties.MessageId = eventId.ToString();
                properties.Type = routingKey;

                _channel.BasicPublish(ExchangeName, routingKey, properties, body);
            }

            _logger.LogInformation("Published news event {RoutingKey} with id {EventId}.", routingKey, eventId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish news event {RoutingKey}.", routingKey);
            return false;
        }
    }

    public void Publish(NewsEvent newsEvent)
    {
        var action = newsEvent.Action?.ToUpperInvariant();
        var routingKey = action switch
        {
            "CREATED" => "news.created",
            "UPDATED" => "news.updated",
            "DELETED" => "news.deleted",
            "PUBLISHED" => "news.published",
            _ => $"news.{newsEvent.Action?.ToLowerInvariant() ?? "updated"}"
        };

        var payload = new
        {
            newsId = newsEvent.NewsId,
            title = newsEvent.TieuDe,
            scope = newsEvent.PhamVi,
            publishedAt = newsEvent.NgayDang,
            action = newsEvent.Action
        };

        PublishInternal(routingKey, payload);
    }

    public Task<bool> PublishAsync(string routingKey, object payload, CancellationToken ct = default)
    {
        return Task.FromResult(PublishInternal(routingKey, payload));
    }

    public void Dispose()
    {
        try { _channel?.Close(); } catch { }
        try { _connection?.Close(); } catch { }
        try { _channel?.Dispose(); } catch { }
        try { _connection?.Dispose(); } catch { }
    }
}
