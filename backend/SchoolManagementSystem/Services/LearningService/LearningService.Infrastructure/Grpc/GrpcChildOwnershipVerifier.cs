using Grpc.Core;
using LearningService.Application.Interfaces;
using SchoolManagementSystem.Contracts.Protos;
using Microsoft.Extensions.Logging;

namespace LearningService.Infrastructure.Grpc;

public sealed class GrpcChildOwnershipVerifier(ParentProtoService.ParentProtoServiceClient parents, StudentAccessProtoService.StudentAccessProtoServiceClient students, ILogger<GrpcChildOwnershipVerifier> logger) : IChildOwnershipVerifier
{
    public async Task<bool> IsParentOfChildAsync(Guid accountId, Guid childId, CancellationToken cancellationToken = default)
    {
        try
        {
            var parent = await parents.GetParentByAccountIdAsync(new GetParentByAccountIdRequest { AccountId = accountId.ToString() }, cancellationToken: cancellationToken);
            var result = await students.CheckParentChildAccessAsync(new CheckParentChildAccessRequest { ChildId = childId.ToString(), ParentId = parent.Id }, cancellationToken: cancellationToken);
            return result.Allowed;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound) { return false; }
        catch (RpcException ex) { logger.LogError(ex, "Could not verify parent-child ownership over gRPC."); throw; }
    }
}
