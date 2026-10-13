using CommunicationService.Infrastructure.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace CommunicationService.Infrastructure.Messaging;

public class RabbitMqConsumerHostedService : BackgroundService
{
    private readonly RabbitMqConnection _rabbitMqConnection;
    private readonly RabbitMqOptions _options;
    private readonly IServiceProvider _serviceProvider;

    private IChannel? _channel;

    public RabbitMqConsumerHostedService(
        RabbitMqConnection rabbitMqConnection,
        IOptions<RabbitMqOptions> options,
        IServiceProvider serviceProvider)
    {
        _rabbitMqConnection = rabbitMqConnection;
        _options = options.Value;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var connection = await _rabbitMqConnection.GetConnectionAsync(stoppingToken);
                _channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

                // Declare topic exchange school.events as well as internal exchange
                await _channel.ExchangeDeclareAsync(
                    exchange: _options.ExchangeName,
                    type: ExchangeType.Direct,
                    durable: true,
                    cancellationToken: stoppingToken);

                // Queue durable để message không mất khi RabbitMQ restart.
                await _channel.QueueDeclareAsync(
                    queue: _options.MessageSentQueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    cancellationToken: stoppingToken);

                await _channel.QueueBindAsync(
                    queue: _options.MessageSentQueueName,
                    exchange: _options.ExchangeName,
                    routingKey: _options.MessageSentRoutingKey,
                    cancellationToken: stoppingToken);

                // Bind also to school.events topic
                await _channel.ExchangeDeclareAsync(
                    exchange: "school.events",
                    type: ExchangeType.Topic,
                    durable: true,
                    cancellationToken: stoppingToken);

                await _channel.QueueBindAsync(
                    queue: _options.MessageSentQueueName,
                    exchange: "school.events",
                    routingKey: "communication.message-sent",
                    cancellationToken: stoppingToken);

                // Chỉ lấy tối đa 10 message chưa ACK cùng lúc.
                await _channel.BasicQosAsync(
                    prefetchSize: 0,
                    prefetchCount: 10,
                    global: false,
                    cancellationToken: stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(_channel);

                consumer.ReceivedAsync += async (_, eventArgs) =>
                {
                    try
                    {
                        using var scope = _serviceProvider.CreateScope();

                        var messageConsumer =
                            scope.ServiceProvider
                                .GetRequiredService<MessageSentConsumer>();

                        await messageConsumer.HandleAsync(
                            eventArgs.Body,
                            stoppingToken);

                        if (_channel is not null && _channel.IsOpen)
                        {
                            await _channel.BasicAckAsync(
                                deliveryTag: eventArgs.DeliveryTag,
                                multiple: false,
                                cancellationToken: stoppingToken);
                        }
                    }
                    catch (Exception exception)
                    {
                        Console.WriteLine($"RabbitMQ Consumer error: {exception.Message}");

                        try
                        {
                            if (_channel is not null && _channel.IsOpen)
                            {
                                await _channel.BasicNackAsync(
                                    deliveryTag: eventArgs.DeliveryTag,
                                    multiple: false,
                                    requeue: false,
                                    cancellationToken: stoppingToken);
                            }
                        }
                        catch { }
                    }
                };

                await _channel.BasicConsumeAsync(
                    queue: _options.MessageSentQueueName,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                Console.WriteLine(
                    $"RabbitMQ Consumer started. " +
                    $"Queue={_options.MessageSentQueueName}");

                // Giữ kết nối đến khi có cancellation.
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"RabbitMQ Consumer connection error: {ex.Message}. Retrying in 5s...");
                try
                {
                    if (_channel is not null)
                    {
                        await _channel.DisposeAsync();
                        _channel = null;
                    }
                }
                catch { }

                try
                {
                    await Task.Delay(5000, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    public override async Task StopAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            if (_channel is not null)
            {
                await _channel.CloseAsync(cancellationToken);
                await _channel.DisposeAsync();
                _channel = null;
            }
        }
        catch { }

        await base.StopAsync(cancellationToken);
    }
}