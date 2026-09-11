using System.Reflection;
using Microsoft.EntityFrameworkCore;
using StudentService.Application.Interfaces;
using StudentService.Domain.Entities;

namespace StudentService.Infrastructure.Data;

public class StudentDbContext : DbContext, IStudentDbContext
{
    public StudentDbContext(DbContextOptions<StudentDbContext> options) : base(options)
    {
    }

    public DbSet<HocSinh> HocSinhs => Set<HocSinh>();

    public DbSet<PhuHuynh> PhuHuynhs => Set<PhuHuynh>();

    public DbSet<PhuHuynh_HocSinh> PhuHuynh_HocSinhs => Set<PhuHuynh_HocSinh>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
