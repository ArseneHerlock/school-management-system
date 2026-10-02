using CommunicationService.Application.Interfaces;
using CommunicationService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Infrastructure.Persistence.Repositories
{
    public class MessageRepository:IMessageRepository
    {
        private readonly CommunicationDbContext _dbcontext;
        public MessageRepository(CommunicationDbContext dbContext)
        {
            _dbcontext = dbContext;
        }
        public async Task AddAsync(Message message,CancellationToken cancellationToken = default)
        {
            await _dbcontext.Messages.AddAsync(message, cancellationToken);
            await _dbcontext.SaveChangesAsync(cancellationToken);
        }
        public async Task<List<Message>> GetByConversationIdAsync(Guid messageConversationId,CancellationToken cancellationToken = default)
        {
            return await _dbcontext.Messages
                .Where(x => x.MessageConversationId == messageConversationId)
                .OrderBy(x => x.MessageSentAt)
                .ToListAsync(cancellationToken);
        }
    }
}
