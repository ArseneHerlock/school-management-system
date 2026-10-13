using Grpc.Core;
using ServiceStatus.Grpc;

namespace ScheduleService.API.Grpc;

public sealed class StatusGrpcService : StatusService.StatusServiceBase
{
    public override Task<StatusResponse> GetStatus(StatusRequest request, ServerCallContext context)
    {
        return Task.FromResult(new StatusResponse
        {
            Service = "ScheduleService",
            Status = "Healthy",
            TimestampUtc = DateTimeOffset.UtcNow.ToString("O")
        });
    }
}
