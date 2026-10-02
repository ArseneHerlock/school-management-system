using CommunicationService.Application.Interfaces;
using CommunicationService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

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

        public async Task<List<Message>> Handle(
            GetMessagesQuery query,
            CancellationToken cancellationToken = default)
        {
            return await _messageRepository.GetByConversationIdAsync(
                query.MessageConversationId,
                cancellationToken);
        }
    }
}
