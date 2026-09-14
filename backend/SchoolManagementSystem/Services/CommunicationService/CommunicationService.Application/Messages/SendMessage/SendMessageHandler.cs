using CommunicationService.Application.Interfaces;
using CommunicationService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Messages.SendMessage
{
    public class SendMessageHandler
    {
        private readonly IMessageRepository _messageRepository;
        public SendMessageHandler(IMessageRepository messageRepository)
        {
            _messageRepository = messageRepository;
        }
        public async Task<Message> Handle(SendMessageCommand command,CancellationToken cancellationToken = default)
        {
            var message = new Message
            {
                MessageId = Guid.NewGuid(),
                MessageConversationId = command.MessageConversationId,
                SenderUserId = command.SenderUserId,
                MessageContent = command.MessageContent,
                MessageType = command.MessageType,
                MessageSentAt = DateTimeOffset.UtcNow
            };
            await _messageRepository.AddAsync(message, cancellationToken);
            return message;
            
        }
    }
}
