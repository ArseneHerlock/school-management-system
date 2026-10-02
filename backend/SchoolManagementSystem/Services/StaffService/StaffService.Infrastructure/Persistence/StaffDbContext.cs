using Microsoft.EntityFrameworkCore;
using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Infrastructure.Persistence
{
    public class StaffDbContext : DbContext
    {
        public StaffDbContext(DbContextOptions<StaffDbContext> options)
            : base(options)
        {
        }

        public DbSet<Staff> Staffs => Set<Staff>();

        public DbSet<Position> Positions => Set<Position>();

        public DbSet<Assignment> Assignments => Set<Assignment>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(StaffDbContext).Assembly);

            base.OnModelCreating(modelBuilder);
        }
    }
}
