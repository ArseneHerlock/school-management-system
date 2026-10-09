using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Contracts.Protos;
using StudentService.Application.Interfaces;

namespace StudentService.API.Grpc;

public sealed class StudentAccessGrpcService(IStudentDbContext db, ILogger<StudentAccessGrpcService> logger)
    : StudentAccessProtoService.StudentAccessProtoServiceBase
{
    public override async Task<CheckParentChildAccessResponse> CheckParentChildAccess(
        CheckParentChildAccessRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.ChildId, out var childId) || string.IsNullOrWhiteSpace(request.ParentId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Valid ChildId and ParentId are required."));

        var allowed = await db.HocSinh_PhuHuynhs
            .AsNoTracking()
            .AnyAsync(x => x.HocSinhId == childId && x.PhuHuynhId == request.ParentId, context.CancellationToken);

        logger.LogInformation("Checked parent-child link for child {ChildId}; allowed={Allowed}", childId, allowed);
        return new CheckParentChildAccessResponse { Allowed = allowed };
    }
}
