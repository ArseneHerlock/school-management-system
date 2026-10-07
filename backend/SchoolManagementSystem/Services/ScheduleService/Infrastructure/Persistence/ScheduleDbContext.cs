using Microsoft.EntityFrameworkCore;
using ScheduleService.Application.Interfaces;
using ScheduleService.Domain.Entities;

namespace ScheduleService.Infrastructure.Persistence;

public sealed class ScheduleDbContext(DbContextOptions<ScheduleDbContext> options) : DbContext(options), IScheduleRepository
{
    public DbSet<ScheduleEntry> Schedules => Set<ScheduleEntry>();
    public DbSet<ScheduleTeacherAssignment> TeacherAssignments => Set<ScheduleTeacherAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyConfigurationsFromAssembly(typeof(ScheduleDbContext).Assembly);

    IQueryable<ScheduleEntry> IScheduleRepository.Query() => Schedules;
    Task<ScheduleEntry?> IScheduleRepository.GetAsync(Guid id, CancellationToken ct) => Schedules.Include(x => x.TeacherAssignments).SingleOrDefaultAsync(x => x.Id == id, ct);
    async Task IScheduleRepository.AddAsync(ScheduleEntry schedule, CancellationToken ct) => await Schedules.AddAsync(schedule, ct);
    void IScheduleRepository.Remove(ScheduleEntry schedule) => Schedules.Remove(schedule);
    Task IScheduleRepository.SaveChangesAsync(CancellationToken ct) => SaveChangesAsync(ct);
}
