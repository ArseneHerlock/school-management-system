using System.Reflection;
using Microsoft.EntityFrameworkCore;
using ParentService.Application.Interfaces;
using ParentService.Domain.Entities;

namespace ParentService.Infrastructure.Data;

public class ParentDbContext : DbContext, IParentDbContext
{
    public ParentDbContext(DbContextOptions<ParentDbContext> options) : base(options)
    {
    }

    public DbSet<PhuHuynh> PhuHuynhs => Set<PhuHuynh>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
