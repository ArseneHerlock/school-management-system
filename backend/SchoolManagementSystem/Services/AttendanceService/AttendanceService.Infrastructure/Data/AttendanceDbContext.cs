using AttendanceService.Application.Interfaces;
using AttendanceService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AttendanceService.Infrastructure.Data
{
    public class AttendanceDbContext : DbContext, IAttendanceDbContext
    {
        public AttendanceDbContext(DbContextOptions<AttendanceDbContext> options) : base(options) { }

        public DbSet<HocSinh> HocSinhs { get; set; }
        public DbSet<DiemDanh> DiemDanhs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            modelBuilder.Entity<HocSinh>().ToTable("HocSinh");
            modelBuilder.Entity<DiemDanh>().ToTable("DiemDanh");

            modelBuilder.Entity<DiemDanh>()
                .HasOne(d => d.HocSinh)
                .WithMany()
                .HasForeignKey(d => d.HocSinhId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
