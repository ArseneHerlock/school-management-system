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
            // Deserialize:
            // Chuyển dữ liệu JSON nhận từ RabbitMQ thành object MessageSentEvent.
            var messageEvent =
                JsonSerializer.Deserialize<MessageSentEvent>(body.Span);

            if (messageEvent is null)
            {
                throw new InvalidOperationException(
                    "Invalid MessageSent Event.");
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