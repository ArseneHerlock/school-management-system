using CommunicationService.Application.Interfaces;
using CommunicationService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Infrastructure.Persistence.Repositories
{
    public class MessageConversationRepository:IMessageConversationRepository
    {
        private readonly CommunicationDbContext _dbContext;
        public MessageConversationRepository(CommunicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task AddAsync(MessageConversation conversation,CancellationToken cancellationToken = default)
        {
            await _dbContext.MessageConversations.AddAsync(conversation, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        public async Task<MessageConversation?> GetByIdAsync(Guid conversationId,CancellationToken cancellationToken = default)
        {
            return await _dbContext.MessageConversations.FirstOrDefaultAsync(x => x.MessageConversationId == conversationId, cancellationToken);
        }
    }
}
