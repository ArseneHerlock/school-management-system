using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using ScheduleService.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ScheduleService.Infrastructure.Messaging;

public sealed class RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger) : IEventPublisher, IAsyncDisposable
{
    private const string Exchange = "school.events";
    private IConnection? _connection;
    private IChannel? _channel;

    public async Task PublishAsync(string eventName, object payload, CancellationToken ct)
    {
        try
        {
            _connection ??= await new ConnectionFactory
            {
                HostName = configuration["RabbitMQ:Host"] ?? "rabbitmq",
                Port = int.TryParse(configuration["RabbitMQ:Port"], out var p) ? p : 5672,
                UserName = configuration["RabbitMQ:Username"] ?? "guest",
                Password = configuration["RabbitMQ:Password"] ?? "guest"
            }.CreateConnectionAsync(ct);
            _channel ??= await _connection.CreateChannelAsync(cancellationToken: ct);
            await _channel.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);
            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));
            await _channel.BasicPublishAsync(Exchange, eventName, body, cancellationToken: ct);
        }
        catch (Exception ex) { logger.LogError(ex, "Failed to publish schedule event {EventName}", eventName); }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
    }
}
