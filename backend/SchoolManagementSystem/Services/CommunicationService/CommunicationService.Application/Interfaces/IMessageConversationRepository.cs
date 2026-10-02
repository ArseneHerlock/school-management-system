using CommunicationService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Interfaces
{
    public interface IMessageConversationRepository
    {
        Task AddAsync(MessageConversation messageConversation, CancellationToken cancellationToken=default);
        Task<MessageConversation> GetByIdAsync(Guid messageId, CancellationToken cancellationToken = default);
    }
}
