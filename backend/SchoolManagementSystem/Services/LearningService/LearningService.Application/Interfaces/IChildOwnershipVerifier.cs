namespace LearningService.Application.Interfaces;

public interface IChildOwnershipVerifier
{
    Task<bool> IsParentOfChildAsync(Guid accountId, Guid childId, CancellationToken cancellationToken = default);
}
