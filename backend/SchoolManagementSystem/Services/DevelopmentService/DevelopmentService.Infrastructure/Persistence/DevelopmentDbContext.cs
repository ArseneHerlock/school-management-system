using DevelopmentService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace DevelopmentService.Infrastructure.Persistence;
public sealed class DevelopmentDbContext(DbContextOptions<DevelopmentDbContext> options) : DbContext(options)
{
    public DbSet<DevelopmentDomain> DevelopmentDomains => Set<DevelopmentDomain>();
    public DbSet<DevelopmentCriterion> DevelopmentCriteria => Set<DevelopmentCriterion>();
    public DbSet<ChildDevelopmentAssessment> ChildDevelopmentAssessments => Set<ChildDevelopmentAssessment>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DevelopmentDomain>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<DevelopmentDomain>().Property(x => x.Code).HasMaxLength(64);
        modelBuilder.Entity<DevelopmentDomain>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        modelBuilder.Entity<DevelopmentCriterion>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<DevelopmentCriterion>().Property(x => x.Name).HasMaxLength(300).IsRequired();
        modelBuilder.Entity<DevelopmentCriterion>().HasOne(x => x.Domain).WithMany(x => x.Criteria).HasForeignKey(x => x.DevelopmentDomainId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ChildDevelopmentAssessment>().HasIndex(x => new { x.ChildId, x.DevelopmentCriterionId, x.AssessedAt });
        modelBuilder.Entity<ChildDevelopmentAssessment>().Property(x => x.AssessmentMethod).HasMaxLength(64);
    }
}
