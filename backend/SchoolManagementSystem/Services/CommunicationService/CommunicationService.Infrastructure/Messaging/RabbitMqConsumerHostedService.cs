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
        var connection = await _rabbitMqConnection.GetConnectionAsync(
    stoppingToken);
        // Tạo channel riêng cho Consumer.
        _channel = await connection.CreateChannelAsync(
    cancellationToken: stoppingToken);

        // Exchange phải tồn tại trước khi bind Queue.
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

        // Binding quy định message có routing key message.sent
        // sẽ được đưa vào Queue này.
        await _channel.QueueBindAsync(
            queue: _options.MessageSentQueueName,
            exchange: _options.ExchangeName,
            routingKey: _options.MessageSentRoutingKey,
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
                // Mỗi message tạo một DI scope riêng.
                using var scope = _serviceProvider.CreateScope();

                var messageConsumer =
                    scope.ServiceProvider
                        .GetRequiredService<MessageSentConsumer>();

                // Consumer xử lý MessageSentEvent
                // và gửi message tới SignalR.
                await messageConsumer.HandleAsync(
                    eventArgs.Body,
                    stoppingToken);

                // ACK = báo RabbitMQ rằng message đã xử lý thành công.
                await _channel.BasicAckAsync(
                    deliveryTag: eventArgs.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);

                Console.WriteLine(
                    $"RabbitMQ message processed successfully. " +
                    $"DeliveryTag={eventArgs.DeliveryTag}");
            }
            catch (Exception exception)
            {
                Console.WriteLine(
                    $"RabbitMQ Consumer error: {exception.Message}");

                // NACK = báo RabbitMQ xử lý thất bại.
                // Requeue=true = đưa message trở lại Queue
                // để có thể xử lý lại.
                await _channel.BasicNackAsync(
                    deliveryTag: eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: true,
                    cancellationToken: stoppingToken);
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

        // Giữ BackgroundService sống trong lúc Consumer hoạt động.
        await Task.Delay(
            Timeout.Infinite,
            stoppingToken);
    }

    public override async Task StopAsync(
        CancellationToken cancellationToken)
    {
        if (_channel is not null)
        {
            await _channel.CloseAsync(cancellationToken);
            await _channel.DisposeAsync();
        }

        await base.StopAsync(cancellationToken);
    }
}