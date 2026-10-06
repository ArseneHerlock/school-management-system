using CommunicationService.Domain.Entities;

namespace CommunicationService.Application.Interfaces;

public interface IMessageConversationRepository
{
    Task AddAsync(MessageConversation messageConversation, CancellationToken cancellationToken = default);
    Task<MessageConversation?> GetByIdAsync(Guid messageId, CancellationToken cancellationToken = default);
    Task<List<MessageConversation>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
