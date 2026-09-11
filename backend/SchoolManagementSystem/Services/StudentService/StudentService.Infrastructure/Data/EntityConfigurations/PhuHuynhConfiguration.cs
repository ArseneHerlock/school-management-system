using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentService.Domain.Entities;

namespace StudentService.Infrastructure.Data.EntityConfigurations;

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

        builder.Property(p => p.TaiKhoanId)
            .HasMaxLength(50);

        builder.Property(p => p.CreatedAt)
            .IsRequired();
    }
}
