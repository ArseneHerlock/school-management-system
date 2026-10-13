using CommunicationService.Application.Contracts;
using CommunicationService.Application.Interfaces;
using CommunicationService.Application.Messages.DTOs;
using CommunicationService.Domain.Enum;
using System.Text.Json;

namespace CommunicationService.Infrastructure.Messaging
{
    public class MessageSentConsumer
    {
        private readonly IMessageRealtimeNotifier _realtimeNotifier;

        public MessageSentConsumer(
            IMessageRealtimeNotifier realtimeNotifier)
        {
            _realtimeNotifier = realtimeNotifier;
        }

        public async Task HandleAsync(
            ReadOnlyMemory<byte> body,
            CancellationToken cancellationToken = default)
        {
            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            MessageSentEvent? messageEvent = null;
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("payload", out var payloadElem))
                {
                    messageEvent = JsonSerializer.Deserialize<MessageSentEvent>(payloadElem.GetRawText(), jsonOptions);
                }
                else
                {
                    messageEvent = JsonSerializer.Deserialize<MessageSentEvent>(doc.RootElement.GetRawText(), jsonOptions);
                }
            }
            catch
            {
                messageEvent = JsonSerializer.Deserialize<MessageSentEvent>(body.Span, jsonOptions);
            }

            if (messageEvent is null)
            {
                throw new InvalidOperationException("Invalid MessageSent Event.");
            }

            // Tạo DTO để gửi cho client.
            // Không gửi trực tiếp Entity/MessageSentEvent xuống client.
            var messageResponse = new MessageResponse
            {
                MessageId = messageEvent.MessageId,

                MessageConversationId =
                    messageEvent.MessageConversationId,

                SenderUserId =
                    messageEvent.SenderUserId,

                MessageContent =
                    messageEvent.MessageContent,

                // RabbitMQ Event dùng int,
                // còn DTO dùng enum MessageType.
                MessageType =
                    (MessageType)messageEvent.MessageType,

                MessageSentAt =
                    messageEvent.MessageSentAt,

                MessageEditAt =
                    messageEvent.MessageEditAt,

                MessageDelAt =
                    messageEvent.MessageDelAt
            };

            // Gửi message tới đúng người nhận thông qua SignalR.
            await _realtimeNotifier.NotifyNewMessageAsync(
                messageEvent.MessageConversationId,
                messageEvent.ReceiverUserId,
                messageResponse,
                cancellationToken);
        }
    }
}