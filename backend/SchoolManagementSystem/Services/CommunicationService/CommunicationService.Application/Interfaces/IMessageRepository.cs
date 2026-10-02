using CommunicationService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Interfaces
{
    public interface IMessageRepository
    {
        Task AddAsync(Message messages, CancellationToken cancellationToken = default);
        Task<List<Message>> GetByConversationIdAsync(Guid messageConversationId,CancellationToken cancellationToken = default);
    }
}
