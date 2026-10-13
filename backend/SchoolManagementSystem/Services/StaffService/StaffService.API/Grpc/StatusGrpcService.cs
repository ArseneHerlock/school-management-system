using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using ServiceStatus.Grpc;

namespace ServiceStatus;

[AllowAnonymous]
public sealed class StatusGrpcService : StatusService.StatusServiceBase
{
    public override Task<StatusResponse> GetStatus(StatusRequest request, ServerCallContext context)
    {
        return Task.FromResult(new StatusResponse
        {
            Service = "StaffService",
            Status = "Healthy",
            TimestampUtc = DateTimeOffset.UtcNow.ToString("O")
        });
    }
}
