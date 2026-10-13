using ActivityService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace ActivityService.Infrastructure.Persistence;
public sealed class ActivityDbContext(DbContextOptions<ActivityDbContext> options) : DbContext(options)
{
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<ActivityDevelopmentCriterion> ActivityDevelopmentCriteria => Set<ActivityDevelopmentCriterion>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Activity>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Activity>().Property(x => x.Code).HasMaxLength(64);
        modelBuilder.Entity<Activity>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        modelBuilder.Entity<ActivityDevelopmentCriterion>().HasIndex(x => new { x.ActivityId, x.DevelopmentCriterionId }).IsUnique();
        modelBuilder.Entity<ActivityDevelopmentCriterion>().HasOne(x => x.Activity).WithMany(x => x.DevelopmentCriteria).HasForeignKey(x => x.ActivityId).OnDelete(DeleteBehavior.Cascade);
    }
}
