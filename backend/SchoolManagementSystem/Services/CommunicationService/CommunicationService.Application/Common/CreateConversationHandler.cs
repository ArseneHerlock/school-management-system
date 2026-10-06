using CommunicationService.Application.Interfaces;
using CommunicationService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Conversations.CreateConversation
{
    
    public class CreateConversationHandler
    {
        private readonly IMessageConversationRepository _reponsity;
        public CreateConversationHandler(IMessageConversationRepository repository)
        {
            _reponsity = repository;
        }
        public async Task<MessageConversation> Handle(CreateConversationCommand command,CancellationToken cancellationToken=default)
        {
            var conversation = new MessageConversation
            {
                MessageConversationId = Guid.NewGuid(),
                UserAId=command.UserAId,
                UserBId=command.UserBId,
                ConversationCreatedAt=DateTimeOffset.UtcNow
            };
            await _reponsity.AddAsync(conversation, cancellationToken);
            return conversation;
        }
    }
}
