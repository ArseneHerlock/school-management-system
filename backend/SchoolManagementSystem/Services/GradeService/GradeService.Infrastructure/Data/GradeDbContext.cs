using GradeService.Application.Interfaces;
using GradeService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GradeService.Infrastructure.Data;

public class GradeDbContext : DbContext, IGradeDbContext
{
    public GradeDbContext(DbContextOptions<GradeDbContext> options) : base(options)
    {
    }

    public DbSet<Khoi> Khois { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GradeDbContext).Assembly);
    }
}