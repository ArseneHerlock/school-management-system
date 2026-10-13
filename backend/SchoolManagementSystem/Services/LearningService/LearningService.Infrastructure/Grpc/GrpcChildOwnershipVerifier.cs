using Grpc.Core;
using LearningService.Application.Interfaces;
using SchoolManagementSystem.Contracts.Protos;
using Microsoft.Extensions.Logging;

namespace LearningService.Infrastructure.Grpc;

public sealed class GrpcChildOwnershipVerifier(
    ParentProtoService.ParentProtoServiceClient parents,
    StudentAccessProtoService.StudentAccessProtoServiceClient students,
    ILogger<GrpcChildOwnershipVerifier> logger) : IChildOwnershipVerifier
{
    public async Task<bool> IsParentOfChildAsync(Guid accountId, Guid childId, CancellationToken cancellationToken = default)
    {
        try
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);

            var parent = await parents.GetParentByAccountIdAsync(
                new GetParentByAccountIdRequest { AccountId = accountId.ToString() },
                deadline: deadline,
                cancellationToken: cancellationToken);

            if (parent is null || string.IsNullOrWhiteSpace(parent.Id))
            {
                return false;
            }

            var result = await students.CheckParentChildAccessAsync(
                new CheckParentChildAccessRequest { ChildId = childId.ToString(), ParentId = parent.Id },
                deadline: deadline,
                cancellationToken: cancellationToken);

            return result.Allowed;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            logger.LogInformation("Parent or student access not found for account {AccountId}, child {ChildId}.", accountId, childId);
            return false;
        }
        catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
        {
            logger.LogWarning(ex, "gRPC service unavailable or deadline exceeded while verifying ownership for account {AccountId}, child {ChildId} ({StatusCode}).",
                accountId, childId, ex.StatusCode);
            return false;
        }
        catch (RpcException ex)
        {
            logger.LogWarning(ex, "gRPC error verifying parent-child ownership for account {AccountId}, child {ChildId} ({StatusCode}).",
                accountId, childId, ex.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error verifying parent-child ownership for account {AccountId}, child {ChildId}.",
                accountId, childId);
            return false;
        }
    }
}
