using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace DevelopmentService.Infrastructure.Messaging;

public sealed class EventConsumer(IConfiguration config, ILogger<EventConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var host = config["RabbitMQ:Host"] ?? config["RabbitMQ:HostName"] ?? "localhost";
        var port = int.TryParse(config["RabbitMQ:Port"], out var p) ? p : 5672;
        var username = config["RabbitMQ:Username"] ?? config["RabbitMQ:UserName"] ?? "guest";
        var password = config["RabbitMQ:Password"] ?? "guest";
        var virtualHost = config["RabbitMQ:VirtualHost"] ?? "/";
        var exchange = config["RabbitMQ:Exchange"] ?? "school.events";
        var queue = config["RabbitMQ:Queue"] ?? "developmentservice.events";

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

        IConnection? conn = null;
        IChannel? channel = null;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                conn = await factory.CreateConnectionAsync(stoppingToken);
                channel = await conn.CreateChannelAsync(cancellationToken: stoppingToken);
                await channel.ExchangeDeclareAsync(exchange, "topic", durable: true, autoDelete: false, cancellationToken: stoppingToken);
                await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
                await channel.QueueBindAsync(queue, exchange, "development.#", cancellationToken: stoppingToken);
                await channel.BasicQosAsync(0, 10, false, stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    try
                    {
                        var payload = Encoding.UTF8.GetString(ea.Body.Span);
                        logger.LogInformation("Development consumer received {RoutingKey}: {Payload}", ea.RoutingKey, payload);
                        await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Development event processing failed for {RoutingKey}", ea.RoutingKey);
                        await channel.BasicNackAsync(ea.DeliveryTag, false, false, stoppingToken);
                    }
                };

                await channel.BasicConsumeAsync(queue, false, consumer, stoppingToken);
                logger.LogInformation("Development consumer listening on queue {Queue} bound to {Exchange}", queue, exchange);

                while (!stoppingToken.IsCancellationRequested && channel.IsOpen)
                {
                    await Task.Delay(1000, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Development RabbitMQ consumer disconnected. Retrying in 5s...");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            finally
            {
                if (channel is not null) await channel.DisposeAsync();
                if (conn is not null) await conn.DisposeAsync();
                channel = null;
                conn = null;
            }
        }
    }
}
