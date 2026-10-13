using CommunicationService.Application.Contracts;
using CommunicationService.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace CommunicationService.Infrastructure.Messaging
{
    public class RabbitMqMessageEventPublisher : IMessageEventPublisher
    {
        private readonly RabbitMqConnection _rabbitMqConnection;
        private readonly RabbitMqOptions _options;

        public RabbitMqMessageEventPublisher(
            RabbitMqConnection rabbitMqConnection,
            IOptions<RabbitMqOptions> options)
        {
            _rabbitMqConnection = rabbitMqConnection;
            _options = options.Value;
        }

        public async Task PublishMessageSentAsync(
            MessageSentEvent messageEvent,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var connection =
                    await _rabbitMqConnection.GetConnectionAsync(
                        cancellationToken);

                await using var channel =
                    await connection.CreateChannelAsync(
                        cancellationToken: cancellationToken);

                await channel.ExchangeDeclareAsync(
                    exchange: _options.ExchangeName,
                    type: ExchangeType.Direct,
                    durable: true,
                    autoDelete: false,
                    cancellationToken: cancellationToken);

                var body = Encoding.UTF8.GetBytes(
                    JsonSerializer.Serialize(messageEvent));

                var properties = new BasicProperties
                {
                    Persistent = true,
                    ContentType = "application/json"
                };

                await channel.BasicPublishAsync(
                    exchange: _options.ExchangeName,
                    routingKey: _options.MessageSentRoutingKey,
                    mandatory: false,
                    basicProperties: properties,
                    body: body,
                    cancellationToken: cancellationToken);

                // Publish to school.events topic with standard envelope
                try
                {
                    await channel.ExchangeDeclareAsync(
                        exchange: "school.events",
                        type: ExchangeType.Topic,
                        durable: true,
                        autoDelete: false,
                        cancellationToken: cancellationToken);

                    var eventId = Guid.NewGuid();
                    var envelope = new
                    {
                        eventId = eventId.ToString(),
                        eventName = "communication.message-sent",
                        source = "CommunicationService",
                        occurredAtUtc = DateTime.UtcNow.ToString("o"),
                        payload = messageEvent
                    };

                    var topicBody = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    }));

                    var topicProps = new BasicProperties
                    {
                        Persistent = true,
                        ContentType = "application/json",
                        MessageId = eventId.ToString(),
                        Type = "communication.message-sent"
                    };

                    await channel.BasicPublishAsync(
                        exchange: "school.events",
                        routingKey: "communication.message-sent",
                        mandatory: false,
                        basicProperties: topicProps,
                        body: topicBody,
                        cancellationToken: cancellationToken);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"RabbitMqMessageEventPublisher school.events publish error: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"RabbitMqMessageEventPublisher publish error: {ex.Message}");
            }
        }
    }
}
