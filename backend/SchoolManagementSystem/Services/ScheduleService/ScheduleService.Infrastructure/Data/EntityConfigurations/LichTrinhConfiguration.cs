using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ScheduleService.Domain.Entities;

namespace ScheduleService.Infrastructure.Data.EntityConfigurations;

public class LichTrinhConfiguration : IEntityTypeConfiguration<LichTrinh>
{
    public void Configure(EntityTypeBuilder<LichTrinh> builder)
    {
        builder.ToTable("LichTrinh");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.TieuDe)
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(x => x.MoTa)
            .HasMaxLength(2000);

        builder.Property(x => x.LoaiSuKien)
            .IsRequired();

        builder.Property(x => x.Ngay)
            .IsRequired();

        builder.Property(x => x.GioBatDau)
            .HasMaxLength(10);

        builder.Property(x => x.GioKetThuc)
            .HasMaxLength(10);

        builder.Property(x => x.DiaDiem)
            .HasMaxLength(250);

        builder.Property(x => x.LopId)
            .HasMaxLength(50);

        builder.Property(x => x.TenLop)
            .HasMaxLength(100);

        builder.Property(x => x.IsToanTruong)
            .HasDefaultValue(false);

        builder.Property(x => x.NguoiTaoId)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.TenNguoiTao)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.VaiTroNguoiTao)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.TrangThai)
            .IsRequired();

        builder.Property(x => x.NguoiDuyetId)
            .HasMaxLength(50);

        builder.Property(x => x.TenNguoiDuyet)
            .HasMaxLength(150);

        builder.Property(x => x.LyDoTuChoi)
            .HasMaxLength(500);

        builder.Property(x => x.GhiChu)
            .HasMaxLength(500);

        // Indexes for fast calendar & role queries
        builder.HasIndex(x => x.Ngay);
        builder.HasIndex(x => x.LopId);
        builder.HasIndex(x => x.TrangThai);
        builder.HasIndex(x => x.LoaiSuKien);
    }
}
