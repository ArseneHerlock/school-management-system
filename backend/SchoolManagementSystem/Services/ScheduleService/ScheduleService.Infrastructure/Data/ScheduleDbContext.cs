using Microsoft.EntityFrameworkCore;
using ScheduleService.Application.Interfaces;
using ScheduleService.Domain.Entities;

namespace ScheduleService.Infrastructure.Data;

public class ScheduleDbContext : DbContext, IScheduleDbContext
{
    public ScheduleDbContext(DbContextOptions<ScheduleDbContext> options) : base(options)
    {
    }

    public DbSet<LichTrinh> LichTrinhs { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ScheduleDbContext).Assembly);
    }
}
