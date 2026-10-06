using CommunicationService.Application.Interfaces;
using CommunicationService.Application.Messages.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CommunicationService.Application.Messages.GetMessages
{
    public class GetMessagesHandler
    {
        private readonly IMessageRepository _messageRepository;

        public GetMessagesHandler(
            IMessageRepository messageRepository)
        {
            _messageRepository = messageRepository;
        }

        public async Task<List<MessageResponse>> Handle(
            GetMessagesQuery query,
            CancellationToken cancellationToken = default)
        {
            var messages = await _messageRepository.GetByConversationIdAsync(
                query.MessageConversationId,
                cancellationToken);

            return messages.Select(message => new MessageResponse
            {
                MessageId = message.MessageId,
                MessageConversationId = message.MessageConversationId,
                SenderUserId = message.SenderUserId,
                MessageContent = message.MessageContent,
                MessageType = message.MessageType,
                MessageSentAt = message.MessageSentAt,
                MessageEditAt = message.MessageEditAt,
                MessageDelAt = message.MessageDelAt
            }).ToList();
        }
    }
}