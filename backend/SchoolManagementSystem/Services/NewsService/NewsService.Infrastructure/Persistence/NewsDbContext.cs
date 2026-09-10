using Microsoft.EntityFrameworkCore;
using NewsService.Domain.Entities;

namespace NewsService.Infrastructure.Persistence;

public class NewsDbContext : DbContext
{
    public NewsDbContext(DbContextOptions<NewsDbContext> options) : base(options) { }

    public DbSet<TinTuc> TinTucs => Set<TinTuc>();
    public DbSet<ChiTietTinTuc> ChiTietTinTucs => Set<ChiTietTinTuc>();
    public DbSet<Media> Medias => Set<Media>();
    public DbSet<NhanSu> NhanSus => Set<NhanSu>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NewsDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
