using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using ServiceStatus.Grpc;

namespace ServiceStatus;

[Authorize]
public sealed class StatusGrpcService : StatusService.StatusServiceBase
{
    public override Task<StatusResponse> GetStatus(StatusRequest request, ServerCallContext context)
    {
        return Task.FromResult(new StatusResponse
        {
            Service = typeof(StatusGrpcService).Assembly.GetName().Name ?? "UnknownService",
            Status = "Healthy",
            TimestampUtc = DateTimeOffset.UtcNow.ToString("O")
        });
    }
}
