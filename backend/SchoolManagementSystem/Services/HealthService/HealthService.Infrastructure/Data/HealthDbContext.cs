using HealthService.Application.Interfaces;
using HealthService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Infrastructure.Data
{
    public class HealthDbContext : DbContext, IHealthDbContext
    {
        public HealthDbContext(DbContextOptions<HealthDbContext> options) : base(options) { }

        public DbSet<ChiSoSucKhoe> ChiSoSucKhoes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ChiSoSucKhoe>(e =>
            {
                e.ToTable("ChiSoSucKhoe");
                e.HasKey(x => x.Id);
                e.Property(x => x.CanNang).HasPrecision(5, 2);
                e.Property(x => x.ChieuCao).HasPrecision(5, 2);
                e.Property(x => x.VongDau).HasPrecision(5, 2);
                e.Property(x => x.VongNguc).HasPrecision(5, 2);
                // Index để query nhanh theo học sinh và ngày đo
                e.HasIndex(x => new { x.HocSinhId, x.NgayDo });
            });
        }
    }
}
