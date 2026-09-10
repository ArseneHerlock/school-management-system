using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NewsService.Domain.Entities;
using NewsService.Domain.Enums;

namespace NewsService.Infrastructure.Persistence.Configurations;

public class TinTucConfiguration : IEntityTypeConfiguration<TinTuc>
{
    public void Configure(EntityTypeBuilder<TinTuc> builder)
    {
        builder.ToTable("tin_tucs");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("id");
        builder.Property(t => t.TieuDe).HasColumnName("tieu_de").HasMaxLength(500).IsRequired();
        builder.Property(t => t.TomTat).HasColumnName("tom_tat").HasMaxLength(1000);
        builder.Property(t => t.PhamVi).HasColumnName("pham_vi").IsRequired()
            .HasConversion<int>();
        builder.Property(t => t.TrangThai).HasColumnName("trang_thai").IsRequired()
            .HasConversion<int>();
        builder.Property(t => t.NgayTao).HasColumnName("ngay_tao").IsRequired();
        builder.Property(t => t.NgayCapNhat).HasColumnName("ngay_cap_nhat");
        builder.Property(t => t.NgayXuatBan).HasColumnName("ngay_xuat_ban");
        builder.Property(t => t.NhanSuId).HasColumnName("nhan_su_id").IsRequired();

        // Index for search performance
        builder.HasIndex(t => t.TrangThai).HasDatabaseName("ix_tin_tucs_trang_thai");
        builder.HasIndex(t => t.PhamVi).HasDatabaseName("ix_tin_tucs_pham_vi");
        builder.HasIndex(t => t.NgayTao).HasDatabaseName("ix_tin_tucs_ngay_tao");
        builder.HasIndex(t => t.NhanSuId).HasDatabaseName("ix_tin_tucs_nhan_su_id");

        // 1-1 relationship with ChiTietTinTuc
        builder.HasOne(t => t.ChiTiet)
            .WithOne()
            .HasForeignKey<ChiTietTinTuc>(c => c.TinTucId)
            .OnDelete(DeleteBehavior.Cascade);

        // 1-N relationship with Media (using backing field)
        builder.HasMany(t => t.DanhSachMedia)
            .WithOne()
            .HasForeignKey(m => m.TinTucId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(t => t.DanhSachMedia)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Soft delete filter
        builder.HasQueryFilter(t => t.TrangThai != TrangThaiTinTuc.DaXoa);
    }
}
