using System;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using RabbitMQ.Client;
using ScheduleService.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ScheduleService.Infrastructure.Messaging;

public sealed class RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger) : IEventPublisher, IAsyncDisposable
{
    private const string DefaultExchange = "school.events";
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    private string Exchange => configuration["RabbitMQ:Exchange"] ?? DefaultExchange;

    public async Task PublishAsync(string eventName, object payload, CancellationToken ct = default)
    {
        try
        {
            await _semaphore.WaitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        try
        {
            if (_connection == null || !_connection.IsOpen || _channel == null || !_channel.IsOpen)
            {
                try
                {
                    if (_channel != null) await _channel.DisposeAsync();
                    if (_connection != null) await _connection.DisposeAsync();
                }
                catch
                {
                    // ignore stale disposal errors
                }

                _channel = null;
                _connection = null;

                var host = configuration["RabbitMQ:Host"]
                    ?? configuration["RabbitMQ:HostName"]
                    ?? "localhost";

                var portStr = configuration["RabbitMQ:Port"];
                var port = int.TryParse(portStr, out var p) ? p : 5672;

                var user = configuration["RabbitMQ:Username"]
                    ?? configuration["RabbitMQ:UserName"]
                    ?? "guest";

                var pass = configuration["RabbitMQ:Password"] ?? "guest";
                var vhost = configuration["RabbitMQ:VirtualHost"] ?? "/";

                var factory = new ConnectionFactory
                {
                    HostName = host,
                    Port = port,
                    UserName = user,
                    Password = pass,
                    VirtualHost = vhost,
                    AutomaticRecoveryEnabled = true,
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
                };

                _connection = await factory.CreateConnectionAsync(ct);
                _channel = await _connection.CreateChannelAsync(cancellationToken: ct);
                await _channel.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);
                logger.LogInformation("RabbitMQ connected to {Host}:{Port} with exchange '{Exchange}' for ScheduleService", host, port, Exchange);
            }

            var eventId = Guid.NewGuid().ToString("D");
            var envelope = new
            {
                eventId = eventId,
                eventName = eventName,
                source = "ScheduleService",
                occurredAtUtc = DateTime.UtcNow.ToString("O"),
                payload = payload
            };

            var json = JsonSerializer.Serialize(envelope, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var body = Encoding.UTF8.GetBytes(json);

            var props = new BasicProperties
            {
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                MessageId = eventId,
                Type = eventName
            };

            await _channel.BasicPublishAsync(Exchange, eventName, mandatory: false, basicProperties: props, body: body, cancellationToken: ct);
            logger.LogDebug("Published schedule event '{EventName}' with id {EventId}", eventName, eventId);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to publish schedule event {EventName}", eventName);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _semaphore.WaitAsync();
            try
            {
                if (_channel is not null) await _channel.DisposeAsync();
                if (_connection is not null) await _connection.DisposeAsync();
                _channel = null;
                _connection = null;
            }
            finally
            {
                _semaphore.Release();
            }
        }
        catch
        {
            // ignore cleanup errors on shutdown
        }
        finally
        {
            _semaphore.Dispose();
        }
    }
}
