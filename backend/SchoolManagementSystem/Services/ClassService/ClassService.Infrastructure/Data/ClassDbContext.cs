using ClassService.Application.Interfaces;
using ClassService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassService.Infrastructure.Data
{
    public class ClassDbContext : DbContext, IClassDbContext
    {
        public ClassDbContext(DbContextOptions<ClassDbContext> options) : base(options) { }

        public DbSet<Lop> Lops { get; set; }
        public DbSet<HocSinhLop> HocSinhLops { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Lop>().ToTable("Lop");
            modelBuilder.Entity<HocSinhLop>().ToTable("HocSinhLop");
            modelBuilder.Entity<HocSinhLop>()
                .HasOne(h => h.Lop)
                .WithMany(l => l.HocSinhLops)
                .HasForeignKey(h => h.LopId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
