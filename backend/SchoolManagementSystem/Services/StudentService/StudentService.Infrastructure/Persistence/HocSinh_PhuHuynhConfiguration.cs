using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentService.Domain.Entities;

namespace StudentService.Infrastructure.Data.EntityConfigurations;

public class HocSinh_PhuHuynhConfiguration : IEntityTypeConfiguration<HocSinh_PhuHuynh>
{
    public void Configure(EntityTypeBuilder<HocSinh_PhuHuynh> builder)
    {
        // Giữ tên bảng là PhuHuynh_HocSinh trong PostgreSQL để tương thích dữ liệu
        builder.ToTable("PhuHuynh_HocSinh");

        builder.HasKey(ph => ph.Id);
        builder.Property(ph => ph.Id).HasMaxLength(50);

        builder.Property(ph => ph.HocSinhId).IsRequired().HasColumnType("uuid");
        builder.Property(ph => ph.PhuHuynhId).IsRequired().HasMaxLength(50);
        builder.Property(ph => ph.QuanHe).HasMaxLength(50);
        builder.Property(ph => ph.LaLienHeChinh).HasDefaultValue(false);
        builder.Property(ph => ph.CreatedAt).IsRequired();

        // Chỉ mục duy nhất: một phụ huynh chỉ liên kết một lần với một học sinh
        builder.HasIndex(ph => new { ph.HocSinhId, ph.PhuHuynhId }).IsUnique();

        // Liên kết nội bộ đến HocSinh entity trong StudentService
        builder.HasOne(ph => ph.HocSinh)
            .WithMany(s => s.PhuHuynhLienKets)
            .HasForeignKey(ph => ph.HocSinhId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
