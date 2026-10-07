using ScheduleService.Application.DTOs;

namespace ScheduleService.Application.Interfaces;

public interface IScheduleApplicationService
{
    Task<IReadOnlyList<ScheduleDto>> GetAsync(ScheduleFilter filter, string role, string? userId, CancellationToken cancellationToken);
    Task<ScheduleDto> GetByIdAsync(Guid id, string role, string? userId, string? classId, CancellationToken cancellationToken);
    Task<ScheduleDto> CreateAsync(CreateScheduleRequest request, string userId, string role, CancellationToken cancellationToken);
    Task<ScheduleDto> UpdateAsync(Guid id, UpdateScheduleRequest request, string userId, string role, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, string userId, string role, CancellationToken cancellationToken);
    Task<ScheduleDto> ApproveAsync(Guid id, string adminId, CancellationToken cancellationToken);
    Task<ScheduleDto> RejectAsync(Guid id, string adminId, string reason, CancellationToken cancellationToken);
}
