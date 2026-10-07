namespace AssessmentService.API.Grpc;

public sealed class StatusGrpcService
    : global::ServiceStatus.ServiceStatus.ServiceStatusBase
{
    public override Task<global::ServiceStatus.StatusResponse> GetStatus(
        global::ServiceStatus.StatusRequest request,
        global::Grpc.Core.ServerCallContext context)
    {
        return Task.FromResult(new global::ServiceStatus.StatusResponse
        {
            Service = "AssessmentService",
            Status = "Healthy",
            TimestampUtc = DateTime.UtcNow.ToString("O")
        });
    }
}