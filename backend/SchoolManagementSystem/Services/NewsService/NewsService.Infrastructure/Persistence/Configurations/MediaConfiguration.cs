using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NewsService.Domain.Entities;

namespace NewsService.Infrastructure.Persistence.Configurations;

public class MediaConfiguration : IEntityTypeConfiguration<Media>
{
    public void Configure(EntityTypeBuilder<Media> builder)
    {
        builder.ToTable("medias");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("id");
        builder.Property(m => m.TinTucId).HasColumnName("tin_tuc_id").IsRequired();
        builder.Property(m => m.TenFile).HasColumnName("ten_file").HasMaxLength(255).IsRequired();
        builder.Property(m => m.DuongDan).HasColumnName("duong_dan").HasMaxLength(1000).IsRequired();
        builder.Property(m => m.KieuFile).HasColumnName("kieu_file").HasMaxLength(100).IsRequired();
        builder.Property(m => m.KichThuoc).HasColumnName("kich_thuoc").IsRequired();
        builder.Property(m => m.NgayTai).HasColumnName("ngay_tai").IsRequired();

        builder.HasIndex(m => m.TinTucId).HasDatabaseName("ix_medias_tin_tuc_id");
    }
}
