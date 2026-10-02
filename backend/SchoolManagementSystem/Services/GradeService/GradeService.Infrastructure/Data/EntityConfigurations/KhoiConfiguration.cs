using GradeService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GradeService.Infrastructure.Data.EntityConfigurations;

public class KhoiConfiguration : IEntityTypeConfiguration<Khoi>
{
    public void Configure(EntityTypeBuilder<Khoi> builder)
    {
        builder.ToTable("Khoi");

        builder.HasKey(k => k.Id);

        builder.Property(k => k.Id)
            .HasColumnName("Id")
            .HasColumnType("uuid")
            .ValueGeneratedNever();

        builder.Property(k => k.MaKhoi)
            .HasColumnName("MaKhoi")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(k => k.TenKhoi)
            .HasColumnName("TenKhoi")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(k => k.DoTuoiBatDau)
            .HasColumnName("DoTuoiBatDau")
            .IsRequired();

        builder.Property(k => k.DoTuoiKetThuc)
            .HasColumnName("DoTuoiKetThuc")
            .IsRequired();

        builder.Property(k => k.MoTa)
            .HasColumnName("MoTa")
            .HasMaxLength(500);

        builder.Property(k => k.CreatedAt)
            .HasColumnName("CreatedAt")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(k => k.UpdatedAt)
            .HasColumnName("UpdatedAt")
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(k => k.MaKhoi)
            .IsUnique();
    }
}