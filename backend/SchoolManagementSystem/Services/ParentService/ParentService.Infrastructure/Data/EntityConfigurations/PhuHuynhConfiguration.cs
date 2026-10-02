using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParentService.Domain.Entities;

namespace ParentService.Infrastructure.Data.EntityConfigurations;

public class PhuHuynhConfiguration : IEntityTypeConfiguration<PhuHuynh>
{
    public void Configure(EntityTypeBuilder<PhuHuynh> builder)
    {
        builder.ToTable("PhuHuynh");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasMaxLength(50);

        builder.Property(p => p.HoTen)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(p => p.SoDienThoai)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(p => p.Email)
            .HasMaxLength(150);

        builder.Property(p => p.DiaChi)
            .HasMaxLength(500);

        builder.Property(p => p.MoiQuanHe)
            .HasMaxLength(50);

        builder.Property(p => p.NgheNghiep)
            .HasMaxLength(150);

        builder.Property(p => p.NoiLamViec)
            .HasMaxLength(250);

        builder.Property(p => p.CCCD)
            .HasMaxLength(20);

        builder.Property(p => p.GioiTinh)
            .HasMaxLength(10);

        builder.Property(p => p.TaiKhoanId)
            .HasMaxLength(50);

        builder.Property(p => p.CreatedAt)
            .IsRequired();
    }
}
