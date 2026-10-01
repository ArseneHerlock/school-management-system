using Microsoft.EntityFrameworkCore;
using ScheduleService.Domain.Entities;

namespace ScheduleService.Application.Interfaces;

public interface IScheduleDbContext
{
    DbSet<LichTrinh> LichTrinhs { get; set; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
