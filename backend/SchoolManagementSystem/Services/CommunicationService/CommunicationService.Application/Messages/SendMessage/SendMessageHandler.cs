using CommunicationService.Application.Contracts;
using CommunicationService.Application.Interfaces;
using CommunicationService.Application.Messages.DTOs;
using CommunicationService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Messages.SendMessage
{
    public class SendMessageHandler
    {
        private readonly IMessageRepository _messageRepository;
        private readonly IMessageConversationRepository _conversationRepository;
        private readonly IMessageEventPublisher _messageEventPublisher;


        public SendMessageHandler(
            IMessageRepository messageRepository,
            IMessageConversationRepository conversationRepository,
            IMessageEventPublisher messageEventPublisher)
        {
            _messageRepository = messageRepository;
            _conversationRepository = conversationRepository;
            _messageEventPublisher = messageEventPublisher;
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
                MessageContent = command.MessageContent,
                MessageType = command.MessageType,
                MessageSentAt = DateTimeOffset.UtcNow
            };

            await _messageRepository.AddAsync(
                message,
                cancellationToken);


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

            await _messageEventPublisher.PublishMessageSentAsync(messageEvent, cancellationToken);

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

            //await _realtimeNotifier.NotifyNewMessageAsync(
            //command.MessageConversationId,
            //receiverUserId,
            //messageResponse,
            //cancellationToken);

            return messageResponse;
        }
    }
}
