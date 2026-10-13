using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace DevelopmentService.Infrastructure.Messaging;

public sealed class RabbitMqEventBus(IConfiguration config, ILogger<RabbitMqEventBus> logger) : IAsyncDisposable
{
    private IConnection? _connection;
    private IChannel? _channel;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private async Task<IChannel?> GetChannelAsync(CancellationToken ct = default)
    {
        if (_channel is not null && _channel.IsOpen)
            return _channel;

        await _lock.WaitAsync(ct);
        try
        {
            if (_channel is not null && _channel.IsOpen)
                return _channel;

            var host = config["RabbitMQ:Host"] ?? config["RabbitMQ:HostName"] ?? "localhost";
            var port = int.TryParse(config["RabbitMQ:Port"], out var p) ? p : 5672;
            var username = config["RabbitMQ:Username"] ?? config["RabbitMQ:UserName"] ?? "guest";
            var password = config["RabbitMQ:Password"] ?? "guest";
            var virtualHost = config["RabbitMQ:VirtualHost"] ?? "/";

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

            _connection = await factory.CreateConnectionAsync(ct);
            _channel = await _connection.CreateChannelAsync(cancellationToken: ct);
            var exchange = config["RabbitMQ:Exchange"] ?? "school.events";
            await _channel.ExchangeDeclareAsync(exchange, "topic", durable: true, autoDelete: false, cancellationToken: ct);
            return _channel;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "RabbitMQ connection could not be established. Will retry on next publish.");
            return null;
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
            var channel = await GetChannelAsync(ct);
            if (channel is null || !channel.IsOpen)
            {
                logger.LogWarning("RabbitMQ channel not available for publishing {RoutingKey}", routingKey);
                return false;
            }

            var exchange = config["RabbitMQ:Exchange"] ?? "school.events";
            var eventId = Guid.NewGuid();
            var envelope = new
            {
                eventId,
                eventName = routingKey,
                source = "DevelopmentService",
                occurredAtUtc = DateTime.UtcNow,
                payload
            };

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope));
            var props = new BasicProperties
            {
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                MessageId = eventId.ToString(),
                Type = routingKey
            };

            await channel.BasicPublishAsync(exchange, routingKey, false, props, body, ct);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "RabbitMQ publish failed for {RoutingKey}", routingKey);
            return false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        try { if (_channel is not null) await _channel.DisposeAsync(); } catch { }
        try { if (_connection is not null) await _connection.DisposeAsync(); } catch { }
        _lock.Dispose();
    }
}
