using CommunicationService.Application.Interfaces;
using CommunicationService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Conversations.GetConversation
{
    public class GetConversationHandler
    {
        private readonly IMessageConversationRepository _responsity;
        public GetConversationHandler(IMessageConversationRepository repository)
        {
            _responsity = repository;
        }
        public async Task<MessageConversation?> Handle(GetConversationQuery query,CancellationToken cancellationToken = default)
        {
            return await _responsity.GetByIdAsync(query.MessageConversationId, cancellationToken);
        }
    }
}
