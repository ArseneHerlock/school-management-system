using Grpc.Core;
using LearningService.API.Protos;
using LearningService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LearningService.API.Grpc;

public sealed class LearningQueryGrpcService(LearningDbContext db) : LearningQuery.LearningQueryBase
{
    public override async Task<GoodChildSummaryResponse> GetGoodChildSummary(GoodChildSummaryRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.ChildId, out var childId) || request.Month is < 1 or > 12 || request.Year is < 2000 or > 2200)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid child/month/year."));
        var record = await db.GoodChildRecords.AsNoTracking().Include(x => x.Flowers).FirstOrDefaultAsync(x => x.ChildId == childId && x.Month == request.Month && x.Year == request.Year, context.CancellationToken);
        if (record is null) throw new RpcException(new Status(StatusCode.NotFound, "Good-child record not found."));
        return new GoodChildSummaryResponse { ChildId = childId.ToString(), Month = record.Month, Year = record.Year, DailyFlowerCount = record.Flowers.Count(x => !x.IsRevoked && x.FlowerType == LearningService.Domain.Enums.FlowerType.Daily), BonusFlowerCount = record.Flowers.Count(x => !x.IsRevoked && x.FlowerType == LearningService.Domain.Enums.FlowerType.Bonus), TeacherComment = record.TeacherComment ?? string.Empty };
    }
}
