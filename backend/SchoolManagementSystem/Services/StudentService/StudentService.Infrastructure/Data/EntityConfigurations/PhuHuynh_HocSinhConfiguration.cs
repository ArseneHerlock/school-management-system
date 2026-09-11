using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentService.Domain.Entities;

namespace StudentService.Infrastructure.Data.EntityConfigurations;

public class PhuHuynh_HocSinhConfiguration : IEntityTypeConfiguration<PhuHuynh_HocSinh>
{
    public void Configure(EntityTypeBuilder<PhuHuynh_HocSinh> builder)
    {
        builder.ToTable("PhuHuynh_HocSinh");

        builder.HasKey(ph => ph.Id);
        builder.Property(ph => ph.Id).HasMaxLength(50);

        builder.Property(ph => ph.PhuHuynhId).IsRequired().HasMaxLength(50);
        builder.Property(ph => ph.HocSinhId).IsRequired().HasMaxLength(50);
        builder.Property(ph => ph.QuanHe).HasMaxLength(50);
        builder.Property(ph => ph.LaLienHeChinh).HasDefaultValue(false);

        builder.HasIndex(ph => new { ph.HocSinhId, ph.PhuHuynhId }).IsUnique();

        builder.HasOne(ph => ph.HocSinh)
            .WithMany(s => s.PhuHuynh_HocSinhs)
            .HasForeignKey(ph => ph.HocSinhId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ph => ph.PhuHuynh)
            .WithMany(p => p.PhuHuynh_HocSinhs)
            .HasForeignKey(ph => ph.PhuHuynhId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
