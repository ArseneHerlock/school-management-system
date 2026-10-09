using Grpc.Core;
using LearningService.API.Protos;

namespace LearningService.API.Grpc;

public sealed class StatusGrpcService : LearningStatus.LearningStatusBase
{
    public override Task<StatusResponse> GetStatus(StatusRequest request, ServerCallContext context) => Task.FromResult(new StatusResponse { Service = "LearningService", Status = "healthy", TimestampUtc = DateTime.UtcNow.ToString("O") });
}
