using ScheduleService.Domain.Entities;

namespace ScheduleService.Application.Interfaces;

public interface IScheduleRepository
{
    IQueryable<ScheduleEntry> Query();
    Task<ScheduleEntry?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(ScheduleEntry schedule, CancellationToken cancellationToken);
    void Remove(ScheduleEntry schedule);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
