using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentService.Domain.Entities;

namespace StudentService.Infrastructure.Data.EntityConfigurations;

public class HocSinhConfiguration : IEntityTypeConfiguration<HocSinh>
{
    public void Configure(EntityTypeBuilder<HocSinh> builder)
    {
        builder.ToTable("HocSinh");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid");

        builder.Property(s => s.TenHocSinh)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(s => s.GioiTinh)
            .HasMaxLength(20);

        builder.Property(s => s.DiaChi)
            .HasMaxLength(250);

        builder.Property(s => s.LopId)
            .HasColumnType("uuid");

        builder.Property(s => s.TrangThaiHoc)
            .HasMaxLength(50);

        builder.Property(s => s.CreatedAt)
            .IsRequired();
    }
}
