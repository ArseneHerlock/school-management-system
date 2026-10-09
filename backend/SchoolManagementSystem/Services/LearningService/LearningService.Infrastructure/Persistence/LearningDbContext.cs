using System.Reflection;
using LearningService.Application.Interfaces;
using LearningService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LearningService.Infrastructure.Persistence;

public sealed class LearningDbContext(DbContextOptions<LearningDbContext> options) : DbContext(options), ILearningDbContext
{
    public DbSet<LearningProduct> LearningProducts => Set<LearningProduct>();
    public DbSet<GoodChildRecord> GoodChildRecords => Set<GoodChildRecord>();
    public DbSet<GoodChildFlower> GoodChildFlowers => Set<GoodChildFlower>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
