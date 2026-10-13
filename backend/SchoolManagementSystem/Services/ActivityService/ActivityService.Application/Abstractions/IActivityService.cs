using ActivityService.Application.DTOs;
namespace ActivityService.Application.Abstractions;
public interface IActivityService
{
 Task<(IReadOnlyList<ActivityResponse> Items,int Total)> GetAllAsync(int page,int pageSize,string? search,bool includeInactive,CancellationToken ct);
 Task<ActivityResponse?> GetByIdAsync(Guid id,CancellationToken ct);
 Task<ActivityResponse> CreateAsync(CreateActivityRequest request,CancellationToken ct);
 Task<bool> UpdateAsync(Guid id,UpdateActivityRequest request,CancellationToken ct);
 Task<bool> DeleteAsync(Guid id,CancellationToken ct);
 Task<bool> SetActiveAsync(Guid id,bool isActive,CancellationToken ct);
 Task<bool> LinkCriterionAsync(Guid activityId,LinkCriterionRequest request,CancellationToken ct);
 Task<bool> UnlinkCriterionAsync(Guid activityId,Guid criterionId,CancellationToken ct);
}
