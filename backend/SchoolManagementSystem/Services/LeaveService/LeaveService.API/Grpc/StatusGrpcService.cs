using Grpc.Core;
using ServiceStatus;

namespace LeaveService.API.Grpc;

public sealed class StatusGrpcService : ServiceStatus.ServiceStatus.ServiceStatusBase
{
    public override Task<StatusResponse> GetStatus(
        StatusRequest request,
        ServerCallContext context)
    {
        return Task.FromResult(new StatusResponse
        {
            Service = "LeaveService",
            Status = "Healthy",
            TimestampUtc = DateTime.UtcNow.ToString("O")
        });
    }
}