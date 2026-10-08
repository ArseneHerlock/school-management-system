using CommunicationService.Application.Contracts;
using CommunicationService.Application.Interfaces;
using CommunicationService.Application.Messages.DTOs;
using CommunicationService.Domain.Entities;
using System;

namespace CommunicationService.Application.Messages.SendMessage
{
    public class SendMessageHandler
    {
        private readonly IMessageRepository _messageRepository;
        private readonly IMessageConversationRepository _conversationRepository;
        private readonly IMessageEventPublisher _messageEventPublisher;
        private readonly IMessageRealtimeNotifier _realtimeNotifier;

        public SendMessageHandler(
            IMessageRepository messageRepository,
            IMessageConversationRepository conversationRepository,
            IMessageEventPublisher messageEventPublisher,
            IMessageRealtimeNotifier realtimeNotifier)
        {
            _messageRepository = messageRepository;
            _conversationRepository = conversationRepository;
            _messageEventPublisher = messageEventPublisher;
            _realtimeNotifier = realtimeNotifier;
        }

        public async Task<MessageResponse> Handle(
            SendMessageCommand command,
            Guid senderUserId,
            CancellationToken cancellationToken = default)
        {
            var conversation = await _conversationRepository.GetByIdAsync(
                command.MessageConversationId,
                cancellationToken);

            if (conversation is null)
                throw new InvalidOperationException(
                    "Message conversation does not exist.");

            Guid receiverUserId;

            if (conversation.UserAId == senderUserId)
            {
                receiverUserId = conversation.UserBId;
            }
            else if (conversation.UserBId == senderUserId)
            {
                receiverUserId = conversation.UserAId;
            }
            else
            {
                throw new UnauthorizedAccessException(
                    "User is not a participant of this conversation.");
            }

            var message = new Message
            {
                MessageId = Guid.NewGuid(),
                MessageConversationId = command.MessageConversationId,
                SenderUserId = senderUserId,
                MessageContent = command.MessageContent.Trim(),
                MessageType = command.MessageType,
                MessageSentAt = DateTimeOffset.UtcNow
            };

            await _messageRepository.AddAsync(
                message,
                cancellationToken);

            var messageResponse = new MessageResponse
            {
                MessageId = message.MessageId,
                MessageConversationId = message.MessageConversationId,
                SenderUserId = message.SenderUserId,
                MessageContent = message.MessageContent,
                MessageType = message.MessageType,
                MessageSentAt = message.MessageSentAt,
                MessageEditAt = message.MessageEditAt,
                MessageDelAt = message.MessageDelAt
            };

            // 1. Phát event cho RabbitMQ như trước.
            var messageEvent = new MessageSentEvent
            {
                MessageId = message.MessageId,
                MessageConversationId = message.MessageConversationId,
                SenderUserId = message.SenderUserId,
                ReceiverUserId = receiverUserId,
                MessageContent = message.MessageContent,
                MessageType = (int)message.MessageType,
                MessageSentAt = message.MessageSentAt,
                MessageEditAt = message.MessageEditAt,
                MessageDelAt = message.MessageDelAt
            };

            await _messageEventPublisher.PublishMessageSentAsync(
                messageEvent,
                cancellationToken);

            // 2. Gửi SignalR trực tiếp để client nhận ngay.
            // RabbitMQ vẫn được giữ cho event-driven workflow/fallback.
            await _realtimeNotifier.NotifyNewMessageAsync(
                message.MessageConversationId,
                receiverUserId,
                messageResponse,
                cancellationToken);

            return messageResponse;
        }
    }
}
