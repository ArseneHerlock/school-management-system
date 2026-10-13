using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace SchoolManagementSystem.Messaging;

public interface IRabbitMqEventPublisher : IDisposable
{
    void Publish(string eventName, object payload);
    Task<bool> PublishAsync(string routingKey, object payload, CancellationToken ct = default);
}

public sealed class RabbitMqEventPublisher : IRabbitMqEventPublisher
{
    private const string ExchangeName = "school.events";
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    private async Task<bool> EnsureConnectedAsync(CancellationToken ct)
    {
        if (_channel is not null && _channel.IsOpen && _connection is not null && _connection.IsOpen)
        {
            return true;
        }

        await _lock.WaitAsync(ct);
        try
        {
            if (_channel is not null && _channel.IsOpen && _connection is not null && _connection.IsOpen)
            {
                return true;
            }

            var host = _configuration["RabbitMQ:Host"] ?? _configuration["RabbitMQ:HostName"] ?? "localhost";
            var factory = new ConnectionFactory
            {
                HostName = host,
                Port = int.TryParse(_configuration["RabbitMQ:Port"], out var port) ? port : 5672,
                UserName = _configuration["RabbitMQ:Username"] ?? "guest",
                Password = _configuration["RabbitMQ:Password"] ?? "guest",
                VirtualHost = _configuration["RabbitMQ:VirtualHost"] ?? "/",
                AutomaticRecoveryEnabled = true,
                RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
            };

            _connection = await factory.CreateConnectionAsync(ct);
            _channel = await _connection.CreateChannelAsync(cancellationToken: ct);
            await _channel.ExchangeDeclareAsync(
                exchange: ExchangeName,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                cancellationToken: ct);

            _logger.LogInformation("RabbitMQ connected to topic exchange '{Exchange}' for CommunicationService", ExchangeName);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to connect to RabbitMQ for CommunicationService.");
            return false;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> PublishAsync(string routingKey, object payload, CancellationToken ct = default)
    {
        try
        {
            if (!await EnsureConnectedAsync(ct))
            {
                _logger.LogWarning("RabbitMQ unavailable; event {RoutingKey} skipped", routingKey);
                return false;
            }

            var eventId = Guid.NewGuid();
            var envelope = new
            {
                eventId = eventId.ToString(),
                eventName = routingKey,
                source = "CommunicationService",
                occurredAtUtc = DateTime.UtcNow.ToString("o"),
                payload
            };

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));

            var properties = new BasicProperties
            {
                ContentType = "application/json",
                Persistent = true,
                MessageId = eventId.ToString(),
                Type = routingKey
            };

            await _lock.WaitAsync(ct);
            try
            {
                if (_channel is null || !_channel.IsOpen)
                {
                    _logger.LogWarning("RabbitMQ channel not open; event {RoutingKey} skipped", routingKey);
                    return false;
                }

                await _channel.BasicPublishAsync(
                    exchange: ExchangeName,
                    routingKey: routingKey,
                    mandatory: false,
                    basicProperties: properties,
                    body: body,
                    cancellationToken: ct);

                _logger.LogInformation("Published event {RoutingKey} with id {EventId}", routingKey, eventId);
                return true;
            }
            finally
            {
                _lock.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish event {RoutingKey} to RabbitMQ", routingKey);
            return false;
        }
    }

    public void Publish(string eventName, object payload)
    {
        _ = PublishAsync(eventName, payload);
    }

    public void Dispose()
    {
        try
        {
            _channel?.DisposeAsync().AsTask().GetAwaiter().GetResult();
            _connection?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
        catch { }
    }
}
